using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Hubs;
using SocialNetwork.Models;

namespace SocialNetwork.Services;

/// <summary>
/// Chat rules shared by the SignalR hub and by ChatController (messages with files):
/// membership checks, saving messages and delivering them to the right connections.
/// </summary>
public class ChatService
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHubContext<ChatHub> _hub;
    private readonly ChatPresenceTracker _presence;

    public ChatService(AppDbContext context, UserManager<ApplicationUser> userManager, IHubContext<ChatHub> hub,
        ChatPresenceTracker presence)
    {
        _context = context;
        _userManager = userManager;
        _hub = hub;
        _presence = presence;
    }

    /// <summary>SignalR group that holds every open chat page of one social network group.</summary>
    public static string HubGroupName(int groupId) => $"group-{groupId}";

    /// <summary>The social network profile linked to the signed-in account, or null.</summary>
    public async Task<User?> GetProfileAsync(ClaimsPrincipal principal)
    {
        var accountId = _userManager.GetUserId(principal);
        if (accountId == null)
        {
            return null;
        }

        return await _context.Users
            .Where(a => a.Id == accountId)
            .Select(a => a.Profile)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Called after a member is removed from a group (MVC page or REST API):
    /// their open chat pages are dropped from the SignalR group and told to close.
    /// </summary>
    public async Task RevokeAccessAsync(int groupId, int profileId)
    {
        foreach (var connectionId in _presence.ConnectionsOf(groupId, profileId))
        {
            await _hub.Groups.RemoveFromGroupAsync(connectionId, HubGroupName(groupId));
            await _hub.Clients.Client(connectionId).SendAsync("AccessRevoked");
            _presence.Leave(connectionId);
        }

        await _hub.Clients.Group(HubGroupName(groupId))
            .SendAsync("PresenceChanged", _presence.OnlineProfiles(groupId));
    }

    public Task<bool> IsMemberAsync(int groupId, int profileId)
        => _context.Memberships.AnyAsync(m => m.GroupId == groupId && m.UserId == profileId);

    /// <summary>The last messages of a group that this member may see: public ones and their own private ones.</summary>
    public async Task<List<ChatMessageDto>> GetHistoryAsync(int groupId, int profileId, int take = 100)
    {
        var messages = await VisibleTo(profileId)
            .Where(m => m.GroupId == groupId)
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .ToListAsync();

        return messages.OrderBy(m => m.SentAt).ThenBy(m => m.Id).Select(ToDto).ToList();
    }

    /// <summary>A message with a file, if the member may see it.</summary>
    public Task<ChatMessage?> FindVisibleAsync(int messageId, int profileId)
        => VisibleTo(profileId).FirstOrDefaultAsync(m => m.Id == messageId);

    /// <summary>Saves a message and sends it: to the whole group, or privately to sender and recipient.</summary>
    public async Task<ChatMessageDto> SendAsync(int groupId, int senderId, int? recipientId, string? text, ChatAttachment? attachment = null)
    {
        text = text?.Trim() ?? string.Empty;
        if (text.Length == 0 && attachment == null)
        {
            throw new ChatException("The message is empty.");
        }

        if (text.Length > ChatMessage.MaxTextLength)
        {
            throw new ChatException($"A message can be at most {ChatMessage.MaxTextLength} characters long.");
        }

        if (!await IsMemberAsync(groupId, senderId))
        {
            throw new ChatException("Only members of this group can write in its chat.");
        }

        if (recipientId != null)
        {
            if (recipientId == senderId)
            {
                throw new ChatException("You cannot send a private message to yourself.");
            }

            if (!await IsMemberAsync(groupId, recipientId.Value))
            {
                throw new ChatException("A private message can only be sent to a member of this group.");
            }
        }

        var message = new ChatMessage
        {
            GroupId = groupId,
            SenderId = senderId,
            RecipientId = recipientId,
            Text = text,
            SentAt = DateTime.Now,
            AttachmentStoredName = attachment?.StoredName,
            AttachmentName = attachment?.OriginalName,
            AttachmentContentType = attachment?.ContentType,
            AttachmentSize = attachment?.Size
        };

        _context.ChatMessages.Add(message);
        await _context.SaveChangesAsync();

        await _context.Entry(message).Reference(m => m.Sender).LoadAsync();
        if (message.RecipientId != null)
        {
            await _context.Entry(message).Reference(m => m.Recipient).LoadAsync();
        }

        var dto = ToDto(message);

        if (message.RecipientId == null)
        {
            await _hub.Clients.Group(HubGroupName(groupId)).SendAsync("ReceiveMessage", dto);
        }
        else
        {
            // SignalR user id = Identity account id; private messages reach only these two people.
            var accountIds = await _context.Users
                .Where(a => a.ProfileId == senderId || a.ProfileId == recipientId)
                .Select(a => a.Id)
                .ToListAsync();
            await _hub.Clients.Users(accountIds).SendAsync("ReceiveMessage", dto);
        }

        return dto;
    }

    private IQueryable<ChatMessage> VisibleTo(int profileId)
        => _context.ChatMessages
            .Include(m => m.Sender)
            .Include(m => m.Recipient)
            .Where(m => _context.Memberships.Any(ms => ms.GroupId == m.GroupId && ms.UserId == profileId))
            .Where(m => m.RecipientId == null || m.SenderId == profileId || m.RecipientId == profileId);

    private static ChatMessageDto ToDto(ChatMessage m) => new()
    {
        Id = m.Id,
        GroupId = m.GroupId,
        SenderId = m.SenderId,
        SenderName = m.Sender.FullName,
        RecipientId = m.RecipientId,
        RecipientName = m.Recipient?.FullName,
        IsPrivate = m.IsPrivate,
        Text = m.Text,
        SentAt = m.SentAt,
        Attachment = m.HasAttachment
            ? new ChatAttachmentDto
            {
                Url = $"/Chat/File/{m.Id}",
                Name = m.AttachmentName ?? "file",
                Size = m.AttachmentSize ?? 0,
                IsImage = m.AttachmentContentType?.StartsWith("image/") == true
            }
            : null
    };
}
