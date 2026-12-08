using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Hubs;
using SocialNetwork.Models;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

/// <summary>Adding, editing and removing group members needs a signed-in account.</summary>
[Authorize]
public class MembershipsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IHubContext<ChatHub> _hub;
    private readonly ChatPresenceTracker _presence;

    public MembershipsController(AppDbContext context, IHubContext<ChatHub> hub, ChatPresenceTracker presence)
    {
        _context = context;
        _hub = hub;
        _presence = presence;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int userId, int groupId, string role, string returnTo)
    {
        if (!DomainOptions.GroupRoles.Contains(role))
        {
            role = "Member";
        }

        var userExists = await _context.UserProfiles.AnyAsync(u => u.Id == userId);
        var groupExists = await _context.Groups.AnyAsync(g => g.Id == groupId);
        if (!userExists || !groupExists)
        {
            return NotFound();
        }

        var alreadyMember = await _context.Memberships
            .AnyAsync(m => m.UserId == userId && m.GroupId == groupId);

        if (alreadyMember)
        {
            TempData["Error"] = "This user is already a member of the group.";
        }
        else
        {
            _context.Memberships.Add(new Membership
            {
                UserId = userId,
                GroupId = groupId,
                Role = role,
                JoinedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "User added to the group.";
        }

        return RedirectBack(returnTo, userId, groupId);
    }

    public async Task<IActionResult> Edit(int userId, int groupId, string? returnTo)
    {
        var membership = await _context.Memberships
            .Include(m => m.User)
            .Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.GroupId == groupId);

        if (membership == null)
        {
            return NotFound();
        }

        ViewBag.ReturnTo = returnTo;
        return View(membership);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Membership membership, string? returnTo)
    {
        var existing = await _context.Memberships
            .Include(m => m.User)
            .Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.UserId == membership.UserId && m.GroupId == membership.GroupId);

        if (existing == null)
        {
            return NotFound();
        }

        // User and Group are navigation properties: they are not posted by the form.
        ModelState.Remove(nameof(Membership.User));
        ModelState.Remove(nameof(Membership.Group));

        if (!ModelState.IsValid)
        {
            existing.Role = membership.Role;
            existing.Note = membership.Note;
            ViewBag.ReturnTo = returnTo;
            return View(existing);
        }

        existing.Role = membership.Role;
        existing.Note = string.IsNullOrWhiteSpace(membership.Note) ? null : membership.Note.Trim();
        await _context.SaveChangesAsync();
        TempData["Success"] = "Membership updated.";
        return RedirectBack(returnTo, membership.UserId, membership.GroupId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int userId, int groupId, string returnTo)
    {
        var membership = await _context.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.GroupId == groupId);

        if (membership != null)
        {
            _context.Memberships.Remove(membership);
            await _context.SaveChangesAsync();

            // A removed member loses the group chat at once, even with the page still open.
            foreach (var connectionId in _presence.ConnectionsOf(groupId, userId))
            {
                await _hub.Groups.RemoveFromGroupAsync(connectionId, ChatService.HubGroupName(groupId));
                await _hub.Clients.Client(connectionId).SendAsync("AccessRevoked");
                _presence.Leave(connectionId);
            }

            await _hub.Clients.Group(ChatService.HubGroupName(groupId))
                .SendAsync("PresenceChanged", _presence.OnlineProfiles(groupId));
            TempData["Success"] = "User removed from the group.";
        }

        return RedirectBack(returnTo, userId, groupId);
    }

    private IActionResult RedirectBack(string? returnTo, int userId, int groupId)
    {
        if (returnTo == "user")
        {
            return RedirectToAction("Details", "Users", new { id = userId });
        }

        return RedirectToAction("Details", "Groups", new { id = groupId });
    }
}
