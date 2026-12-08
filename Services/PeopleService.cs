using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;

namespace SocialNetwork.Services;

/// <summary>
/// One person = one account (to sign in, ASP.NET Core Identity) + one profile (shown in the
/// list of users, member of groups). This service keeps the two together: they are created,
/// changed (email and name) and deleted at the same time.
/// </summary>
public class PeopleService
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PeopleService(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    /// <summary>True when another person already uses this email (as a profile or as a login).</summary>
    /// <param name="email">The email to check (a profile email is also the login).</param>
    /// <param name="exceptProfileId">The person being edited (their own email is not "taken").</param>
    /// <param name="exceptAccountId">An account without a profile that is creating its profile.</param>
    public async Task<bool> EmailTakenAsync(string email, int? exceptProfileId = null, string? exceptAccountId = null)
    {
        email = email.Trim();
        var normalized = _userManager.NormalizeEmail(email);

        return await _context.UserProfiles.AnyAsync(p => p.Email == email && p.Id != exceptProfileId)
            || await _context.Users.AnyAsync(a => a.NormalizedEmail == normalized
                && a.Id != exceptAccountId
                && (exceptProfileId == null || a.ProfileId != exceptProfileId));
    }

    public Task<ApplicationUser?> AccountOfAsync(int profileId)
        => _context.Users.FirstOrDefaultAsync(a => a.ProfileId == profileId);

    /// <summary>
    /// Creates a person: the profile and its account (with the given password and role).
    /// Both are saved in one transaction, so a failure leaves nothing behind.
    /// </summary>
    public async Task<IReadOnlyList<string>> CreateAsync(User profile, string password, string role = Roles.User)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        profile.Email = profile.Email.Trim();
        profile.RegisteredAt = DateTime.Now;
        _context.UserProfiles.Add(profile);
        await _context.SaveChangesAsync();

        var account = new ApplicationUser
        {
            UserName = profile.Email,
            Email = profile.Email,
            EmailConfirmed = true,
            DisplayName = profile.FullName,
            RegisteredAt = profile.RegisteredAt,
            ProfileId = profile.Id
        };

        var result = await _userManager.CreateAsync(account, password);
        if (result.Succeeded)
        {
            result = await _userManager.AddToRoleAsync(account, role);
        }

        if (!result.Succeeded)
        {
            _context.Entry(profile).State = EntityState.Detached;
            return result.Errors.Select(e => e.Description).ToList(); // the transaction is rolled back
        }

        await transaction.CommitAsync();
        return [];
    }

    /// <summary>Gives an existing account (registered without a profile) its profile.</summary>
    public async Task AttachProfileAsync(ApplicationUser account, User profile)
    {
        profile.RegisteredAt = DateTime.Now;
        _context.UserProfiles.Add(profile);
        await _context.SaveChangesAsync();

        account.ProfileId = profile.Id;
        await SyncAccountAsync(profile, account);
    }

    /// <summary>After a profile is edited: the account signs in with the same email and shows the same name.</summary>
    public async Task<IReadOnlyList<string>> SyncAccountAsync(User profile, ApplicationUser? account = null)
    {
        account ??= await AccountOfAsync(profile.Id);
        if (account == null)
        {
            return [];
        }

        account.DisplayName = profile.FullName;
        account.Email = profile.Email;
        account.UserName = profile.Email;
        var result = await _userManager.UpdateAsync(account);
        return result.Errors.Select(e => e.Description).ToList();
    }

    /// <summary>Deletes a person: the account and the profile (memberships and chat messages go with it).</summary>
    public async Task DeleteAsync(int profileId)
    {
        var account = await AccountOfAsync(profileId);
        if (account != null)
        {
            await _userManager.DeleteAsync(account);
        }

        var profile = await _context.UserProfiles.FindAsync(profileId);
        if (profile != null)
        {
            _context.UserProfiles.Remove(profile);
            await _context.SaveChangesAsync();
        }
    }
}
