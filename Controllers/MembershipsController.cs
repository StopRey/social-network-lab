using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Models;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

/// <summary>
/// Joining, leaving and managing group members. Who may do what is decided by
/// <see cref="AccessService"/>: users join public groups and leave groups themselves,
/// group Administrators and Moderators manage members.
/// </summary>
[Authorize]
public class MembershipsController : Controller
{
    private readonly AppDbContext _context;
    private readonly ChatService _chat;
    private readonly AccessService _access;

    public MembershipsController(AppDbContext context, ChatService chat, AccessService access)
    {
        _context = context;
        _chat = chat;
        _access = access;
    }

    /// <summary>Adds a user to a group (also used by the "Join group" button with the user's own id).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int userId, int groupId, string? role, string returnTo)
    {
        role ??= AccessService.GroupMember;
        if (!DomainOptions.GroupRoles.Contains(role))
        {
            role = AccessService.GroupMember;
        }

        var userExists = await _context.UserProfiles.AnyAsync(u => u.Id == userId);
        var groupExists = await _context.Groups.AnyAsync(g => g.Id == groupId);
        if (!userExists || !groupExists)
        {
            return NotFound();
        }

        var me = await _access.CurrentAsync();
        var check = await _access.CheckAddAsync(me, groupId, userId, role);
        if (!check.Allowed)
        {
            TempData["Error"] = check.Message;
            return RedirectBack(returnTo, userId, groupId);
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
            TempData["Success"] = userId == me.ProfileId ? "You joined the group." : "User added to the group.";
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

        if (!await _access.CanManageGroupAsync(await _access.CurrentAsync(), groupId))
        {
            return Forbid();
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

        var check = await _access.CheckChangeAsync(await _access.CurrentAsync(), existing, membership.Role);
        if (check.StatusCode == StatusCodes.Status403Forbidden)
        {
            return Forbid();
        }

        if (!check.Allowed)
        {
            ModelState.AddModelError(nameof(Membership.Role), check.Message!);
        }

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

    /// <summary>Removes a member from a group, or lets the user leave it.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int userId, int groupId, string returnTo)
    {
        var membership = await _context.Memberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.GroupId == groupId);

        if (membership != null)
        {
            var me = await _access.CurrentAsync();
            var check = await _access.CheckRemoveAsync(me, membership);
            if (!check.Allowed)
            {
                TempData["Error"] = check.Message;
                return RedirectBack(returnTo, userId, groupId);
            }

            _context.Memberships.Remove(membership);
            await _context.SaveChangesAsync();

            // A removed member loses the group chat at once, even with the page still open.
            await _chat.RevokeAccessAsync(groupId, userId);
            TempData["Success"] = userId == me.ProfileId ? "You left the group." : "User removed from the group.";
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
