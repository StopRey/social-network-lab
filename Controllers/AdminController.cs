using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;
using SocialNetwork.Models.Admin;

namespace SocialNetwork.Controllers;

/// <summary>Admin panel: manages the registered accounts. Only for the Admin role.</summary>
[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;

    public AdminController(UserManager<ApplicationUser> userManager, AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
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

        await FillProfilesAsync(account.Id, account.ProfileId);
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
        model.SelectedRoles = model.SelectedRoles.Where(r => Roles.All.Contains(r)).Distinct().ToList();

        if (model.IsCurrentUser && !model.SelectedRoles.Contains(Roles.Admin))
        {
            ModelState.AddModelError(nameof(model.SelectedRoles), "You cannot remove the Admin role from your own account.");
        }

        if (model.ProfileId != null)
        {
            if (!await _context.UserProfiles.AnyAsync(p => p.Id == model.ProfileId))
            {
                ModelState.AddModelError(nameof(model.ProfileId), "Choose a profile from the list.");
            }
            else if (await _context.Users.AnyAsync(a => a.ProfileId == model.ProfileId && a.Id != account.Id))
            {
                ModelState.AddModelError(nameof(model.ProfileId), "This profile is already linked to another account.");
            }
        }

        var other = await _userManager.FindByEmailAsync(model.Email);
        if (other != null && other.Id != account.Id)
        {
            ModelState.AddModelError(nameof(model.Email), "Another account already uses this email.");
        }

        if (!ModelState.IsValid)
        {
            await FillProfilesAsync(account.Id, model.ProfileId);
            return View(model);
        }

        account.DisplayName = model.DisplayName.Trim();
        account.ProfileId = model.ProfileId;
        account.Email = model.Email;
        account.UserName = model.Email;
        var errors = new List<IdentityError>();
        errors.AddRange((await _userManager.UpdateAsync(account)).Errors);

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

            await FillProfilesAsync(account.Id, model.ProfileId);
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

        var result = await _userManager.DeleteAsync(account);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"Account {account.Email} deleted."
            : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Profiles that this account may be linked to: free ones and its current one.</summary>
    private async Task FillProfilesAsync(string accountId, int? selected)
    {
        var profiles = await _context.UserProfiles
            .Where(p => !_context.Users.Any(a => a.ProfileId == p.Id && a.Id != accountId))
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Select(p => new { p.Id, Name = p.FirstName + " " + p.LastName + " (" + p.Email + ")" })
            .ToListAsync();
        ViewBag.Profiles = new SelectList(profiles, "Id", "Name", selected);
    }
}
