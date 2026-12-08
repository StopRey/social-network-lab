using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;
using SocialNetwork.Models.Admin;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

/// <summary>
/// Admin panel: the same people as in the list of users, seen from the sign-in side —
/// their roles, password and locking. Only for the Admin role. Name and email are edited
/// in the person's profile; deleting here deletes the whole person.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PeopleService _people;

    public AdminController(UserManager<ApplicationUser> userManager, PeopleService people)
    {
        _userManager = userManager;
        _people = people;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _userManager.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(a =>
                EF.Functions.Like(a.DisplayName, pattern) ||
                EF.Functions.Like(a.Email!, pattern));
        }

        var accounts = await query.Include(a => a.Profile).OrderBy(a => a.DisplayName).ToListAsync();
        var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
        var currentId = _userManager.GetUserId(User);

        var rows = new List<AccountRow>();
        foreach (var account in accounts)
        {
            rows.Add(new AccountRow
            {
                Id = account.Id,
                DisplayName = account.DisplayName,
                Email = account.Email ?? string.Empty,
                RegisteredAt = account.RegisteredAt,
                Roles = await _userManager.GetRolesAsync(account),
                ProfileName = account.Profile?.FullName,
                ProfileId = account.ProfileId,
                IsLocked = await _userManager.IsLockedOutAsync(account),
                IsCurrentUser = account.Id == currentId
            });
        }

        var all = await _userManager.Users.ToListAsync();
        var lockedCount = 0;
        foreach (var account in all)
        {
            if (await _userManager.IsLockedOutAsync(account))
            {
                lockedCount++;
            }
        }

        return View(new AdminIndexViewModel
        {
            Accounts = rows,
            Search = search,
            TotalCount = all.Count,
            AdminCount = admins.Count,
            LockedCount = lockedCount
        });
    }

    public async Task<IActionResult> Edit(string id)
    {
        var account = await _userManager.FindByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        return View(new EditAccountViewModel
        {
            Id = account.Id,
            DisplayName = account.DisplayName,
            Email = account.Email ?? string.Empty,
            SelectedRoles = (await _userManager.GetRolesAsync(account)).ToList(),
            ProfileId = account.ProfileId,
            RegisteredAt = account.RegisteredAt,
            IsCurrentUser = account.Id == _userManager.GetUserId(User)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditAccountViewModel model)
    {
        var account = await _userManager.FindByIdAsync(model.Id);
        if (account == null)
        {
            return NotFound();
        }

        model.IsCurrentUser = account.Id == _userManager.GetUserId(User);
        model.RegisteredAt = account.RegisteredAt;
        model.DisplayName = account.DisplayName;
        model.Email = account.Email ?? string.Empty;
        model.ProfileId = account.ProfileId;
        model.SelectedRoles = model.SelectedRoles.Where(r => Roles.All.Contains(r)).Distinct().ToList();

        if (model.IsCurrentUser && !model.SelectedRoles.Contains(Roles.Admin))
        {
            ModelState.AddModelError(nameof(model.SelectedRoles), "You cannot remove the Admin role from your own account.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var errors = new List<IdentityError>();

        var current = await _userManager.GetRolesAsync(account);
        errors.AddRange((await _userManager.RemoveFromRolesAsync(account, current.Except(model.SelectedRoles))).Errors);
        errors.AddRange((await _userManager.AddToRolesAsync(account, model.SelectedRoles.Except(current))).Errors);

        if (!string.IsNullOrEmpty(model.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(account);
            errors.AddRange((await _userManager.ResetPasswordAsync(account, token, model.NewPassword)).Errors);
        }

        if (errors.Any())
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        TempData["Success"] = $"Account {account.Email} updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var account = await _userManager.FindByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        if (account.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot lock your own account.";
            return RedirectToAction(nameof(Index));
        }

        if (await _userManager.IsLockedOutAsync(account))
        {
            await _userManager.SetLockoutEndDateAsync(account, null);
            await _userManager.ResetAccessFailedCountAsync(account);
            TempData["Success"] = $"Account {account.Email} unlocked.";
        }
        else
        {
            await _userManager.SetLockoutEnabledAsync(account, true);
            await _userManager.SetLockoutEndDateAsync(account, DateTimeOffset.MaxValue);
            await _userManager.UpdateSecurityStampAsync(account); // ends the account's current sign-in
            TempData["Success"] = $"Account {account.Email} locked.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(string id)
    {
        var account = await _userManager.FindByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        ViewBag.Roles = await _userManager.GetRolesAsync(account);
        ViewBag.IsCurrentUser = account.Id == _userManager.GetUserId(User);
        return View(account);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var account = await _userManager.FindByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        if (account.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Index));
        }

        // The whole person goes: account, profile, memberships and chat messages.
        if (account.ProfileId != null)
        {
            await _people.DeleteAsync(account.ProfileId.Value);
        }
        else
        {
            await _userManager.DeleteAsync(account);
        }

        TempData["Success"] = $"User {account.Email} deleted.";
        return RedirectToAction(nameof(Index));
    }
}
