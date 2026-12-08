using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;

namespace SocialNetwork.Services;

/// <summary>Who is making the request: signed in or not, site administrator or not, and their profile.</summary>
public record CurrentUser(bool IsAuthenticated, bool IsAdmin, int? ProfileId)
{
    public static readonly CurrentUser Anonymous = new(false, false, null);
}

/// <summary>The result of a permission check: allowed, or the HTTP status and message to show.</summary>
public record AccessCheck(bool Allowed, int StatusCode, string? Message)
{
    public static readonly AccessCheck Ok = new(true, StatusCodes.Status200OK, null);

    public static AccessCheck Forbidden(string message) => new(false, StatusCodes.Status403Forbidden, message);

    public static AccessCheck Conflict(string message) => new(false, StatusCodes.Status409Conflict, message);
}

/// <summary>
/// The access rules of the social network, shared by the MVC pages and the REST API:
/// <list type="bullet">
/// <item>guests only view;</item>
/// <item>a signed-in user edits only their own profile, creates groups (and becomes their
/// Administrator), joins public groups and leaves groups;</item>
/// <item>a group Administrator edits and deletes the group and manages members and roles;
/// a group Moderator adds members and removes ordinary members;</item>
/// <item>the site administrator (role Admin) may do everything.</item>
/// </list>
/// </summary>
public class AccessService
{
    public const string GroupAdministrator = "Administrator";
    public const string GroupModerator = "Moderator";
    public const string GroupMember = "Member";

    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHttpContextAccessor _http;
    private CurrentUser? _current;

    public AccessService(AppDbContext context, UserManager<ApplicationUser> userManager, IHttpContextAccessor http)
    {
        _context = context;
        _userManager = userManager;
        _http = http;
    }

    /// <summary>The user of the current request (looked up once per request).</summary>
    public async Task<CurrentUser> CurrentAsync()
    {
        if (_current != null)
        {
            return _current;
        }

        var principal = _http.HttpContext?.User;
        var accountId = principal == null ? null : _userManager.GetUserId(principal);
        if (principal?.Identity?.IsAuthenticated != true || accountId == null)
        {
            return _current = CurrentUser.Anonymous;
        }

        var profileId = await _context.Users
            .Where(a => a.Id == accountId)
            .Select(a => a.ProfileId)
            .FirstOrDefaultAsync();

        return _current = new CurrentUser(true, principal.IsInRole(Roles.Admin), profileId);
    }

    // ---------- Profiles ----------

    /// <summary>
    /// The site administrator adds new people (profile + account); an account that has no
    /// profile yet (registered before profiles were required) creates its own.
    /// </summary>
    public static bool CanCreateProfile(CurrentUser me) => me.IsAdmin || (me.IsAuthenticated && me.ProfileId == null);

    public static bool CanEditProfile(CurrentUser me, int profileId) => me.IsAdmin || me.ProfileId == profileId;

    /// <summary>Only the site administrator deletes people, and not themselves.</summary>
    public static bool CanDeleteProfile(CurrentUser me, int profileId) => me.IsAdmin && me.ProfileId != profileId;

    // ---------- Groups ----------

    /// <summary>Anyone with a profile can found a group; the site administrator always can.</summary>
    public static bool CanCreateGroup(CurrentUser me) => me.IsAdmin || me.ProfileId != null;

    /// <summary>The role of the current user in a group, or null when they are not a member.</summary>
    public async Task<string?> MyRoleAsync(CurrentUser me, int groupId)
    {
        if (me.ProfileId == null)
        {
            return null;
        }

        return await _context.Memberships
            .Where(m => m.GroupId == groupId && m.UserId == me.ProfileId)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();
    }

    /// <summary>Edit or delete the group, change roles: site administrator or group Administrator.</summary>
    public async Task<bool> CanManageGroupAsync(CurrentUser me, int groupId)
        => me.IsAdmin || await MyRoleAsync(me, groupId) == GroupAdministrator;

    /// <summary>Ids of the groups the current user may manage (all of them for the site administrator).</summary>
    public async Task<HashSet<int>> ManagedGroupIdsAsync(CurrentUser me)
    {
        if (me.IsAdmin)
        {
            return (await _context.Groups.Select(g => g.Id).ToListAsync()).ToHashSet();
        }

        if (me.ProfileId == null)
        {
            return [];
        }

        return (await _context.Memberships
            .Where(m => m.UserId == me.ProfileId && m.Role == GroupAdministrator)
            .Select(m => m.GroupId)
            .ToListAsync()).ToHashSet();
    }

    /// <summary>Roles the current user may give when adding a member or changing a role.</summary>
    public static string[] AssignableRoles(CurrentUser me, string? myRole)
    {
        if (me.IsAdmin || myRole == GroupAdministrator)
        {
            return DomainOptions.GroupRoles;
        }

        return myRole == GroupModerator ? [GroupMember] : [];
    }

    // ---------- Memberships ----------

    /// <summary>
    /// Adding a user to a group. Joining yourself works for public groups (as Member);
    /// otherwise a group Administrator or Moderator adds people (a Moderator only as Member).
    /// </summary>
    public async Task<AccessCheck> CheckAddAsync(CurrentUser me, int groupId, int userId, string role)
    {
        if (!me.IsAuthenticated)
        {
            return AccessCheck.Forbidden("Sign in first.");
        }

        var myRole = await MyRoleAsync(me, groupId);

        if (me.ProfileId == userId && !me.IsAdmin && myRole == null)
        {
            var isPrivate = await _context.Groups.Where(g => g.Id == groupId).Select(g => g.IsPrivate).FirstOrDefaultAsync();
            if (isPrivate)
            {
                return AccessCheck.Forbidden("This group is private: ask its administrator to add you.");
            }

            return role == GroupMember
                ? AccessCheck.Ok
                : AccessCheck.Forbidden("You can join a group only as a Member.");
        }

        var allowed = AssignableRoles(me, myRole);
        if (allowed.Length == 0)
        {
            return AccessCheck.Forbidden("Only administrators and moderators of this group can add members.");
        }

        return allowed.Contains(role)
            ? AccessCheck.Ok
            : AccessCheck.Forbidden("A moderator can add people only as Members.");
    }

    /// <summary>Changing a member's role or note: site administrator or group Administrator.</summary>
    public async Task<AccessCheck> CheckChangeAsync(CurrentUser me, Membership target, string newRole)
    {
        if (!await CanManageGroupAsync(me, target.GroupId))
        {
            return AccessCheck.Forbidden("Only administrators of this group can change roles.");
        }

        if (!me.IsAdmin && target.Role == GroupAdministrator && newRole != GroupAdministrator
            && await IsLastAdministratorAsync(target))
        {
            return AccessCheck.Conflict("The group must keep at least one Administrator.");
        }

        return AccessCheck.Ok;
    }

    /// <summary>
    /// Removing a member: anyone may leave a group; a group Administrator removes anybody,
    /// a Moderator removes ordinary members; the site administrator removes anybody.
    /// </summary>
    public async Task<AccessCheck> CheckRemoveAsync(CurrentUser me, Membership target)
    {
        if (!me.IsAuthenticated)
        {
            return AccessCheck.Forbidden("Sign in first.");
        }

        if (me.IsAdmin)
        {
            return AccessCheck.Ok;
        }

        var myRole = await MyRoleAsync(me, target.GroupId);
        var isSelf = me.ProfileId == target.UserId;
        var allowed = isSelf
            || myRole == GroupAdministrator
            || (myRole == GroupModerator && target.Role == GroupMember);

        if (!allowed)
        {
            return AccessCheck.Forbidden("You cannot remove this member.");
        }

        if (target.Role == GroupAdministrator && await IsLastAdministratorAsync(target))
        {
            return AccessCheck.Conflict(isSelf
                ? "You are the only Administrator: make someone else Administrator before leaving."
                : "The group must keep at least one Administrator.");
        }

        return AccessCheck.Ok;
    }

    /// <summary>Can the current user remove this member? Used by the views to show the button.</summary>
    public static bool CanRemoveMember(CurrentUser me, string? myRole, Membership target)
        => me.IsAdmin
            || me.ProfileId == target.UserId
            || myRole == GroupAdministrator
            || (myRole == GroupModerator && target.Role == GroupMember);

    private async Task<bool> IsLastAdministratorAsync(Membership target)
        => !await _context.Memberships.AnyAsync(m =>
            m.GroupId == target.GroupId && m.UserId != target.UserId && m.Role == GroupAdministrator);
}
