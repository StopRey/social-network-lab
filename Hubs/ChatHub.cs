using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SocialNetwork.Models;
using SocialNetwork.Services;

namespace SocialNetwork.Hubs;

/// <summary>
/// Real-time group chats. Every chat page connects here, joins the SignalR group of its
/// social network group and receives "ReceiveMessage", "PresenceChanged" and "UserTyping".
/// Only signed-in accounts linked to a member of the group get in.
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chat;
    private readonly ChatPresenceTracker _presence;

    public ChatHub(ChatService chat, ChatPresenceTracker presence)
    {
        _chat = chat;
        _presence = presence;
    }

    public async Task JoinGroup(int groupId)
    {
        var me = await RequireMemberAsync(groupId);

        var previous = _presence.Leave(Context.ConnectionId);
        if (previous != null && previous.GroupId != groupId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatService.HubGroupName(previous.GroupId));
            await BroadcastPresenceAsync(previous.GroupId);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ChatService.HubGroupName(groupId));
        _presence.Join(Context.ConnectionId, groupId, me.Id);
        await BroadcastPresenceAsync(groupId);
    }

    /// <summary>recipientId == null: message for the whole group; otherwise a private message.</summary>
    public async Task SendMessage(int groupId, string? text, int? recipientId)
    {
        var me = await RequireMemberAsync(groupId);
        try
        {
            await _chat.SendAsync(groupId, me.Id, recipientId, text);
        }
        catch (ChatException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task Typing(int groupId)
    {
        var me = await RequireMemberAsync(groupId);
        await Clients.OthersInGroup(ChatService.HubGroupName(groupId)).SendAsync("UserTyping", me.Id, me.FullName);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var previous = _presence.Leave(Context.ConnectionId);
        if (previous != null)
        {
            await BroadcastPresenceAsync(previous.GroupId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private Task BroadcastPresenceAsync(int groupId)
        => Clients.Group(ChatService.HubGroupName(groupId)).SendAsync("PresenceChanged", _presence.OnlineProfiles(groupId));

    /// <summary>The caller's profile; fails unless it is a member of the group.</summary>
    private async Task<User> RequireMemberAsync(int groupId)
    {
        var profile = await _chat.GetProfileAsync(Context.User!)
            ?? throw new HubException("Your account is not linked to a social network profile.");

        if (!await _chat.IsMemberAsync(groupId, profile.Id))
        {
            throw new HubException("Only members of this group can use its chat.");
        }

        return profile;
    }
}
