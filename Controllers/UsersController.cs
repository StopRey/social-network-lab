using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

/// <summary>
/// Viewing is open to everyone. A signed-in user edits only their own profile;
/// the site administrator creates, edits and deletes any profile (see <see cref="AccessService"/>).
/// </summary>
[Authorize]
public class UsersController : Controller
{
    private readonly AppDbContext _context;
    private readonly AccessService _access;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PeopleService _people;

    public UsersController(AppDbContext context, AccessService access, UserManager<ApplicationUser> userManager,
        PeopleService people)
    {
        _context = context;
        _access = access;
        _userManager = userManager;
        _people = people;
    }

    /// <summary>Create (id == null) or edit (id given) is allowed for the current user.</summary>
    private async Task<bool> MayWrite(int? id)
    {
        var me = await _access.CurrentAsync();
        return id == null ? AccessService.CanCreateProfile(me) : AccessService.CanEditProfile(me, id.Value);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.UserProfiles.Include(u => u.Memberships).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.Like(u.FirstName, pattern) ||
                EF.Functions.Like(u.LastName, pattern) ||
                EF.Functions.Like(u.Email, pattern) ||
                EF.Functions.Like(u.City, pattern));
        }

        ViewBag.Search = search;
        ViewBag.Me = await _access.CurrentAsync();
        var users = await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
        return View(users);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var user = await _context.UserProfiles
            .Include(u => u.Memberships)
            .ThenInclude(m => m.Group)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound();
        }

        var me = await _access.CurrentAsync();
        var isMe = me.ProfileId == user.Id;
        var joinedIds = user.Memberships.Select(m => m.GroupId).ToList();

        // The site administrator may add this user to any group; the user may join public groups.
        var availableGroups = me.IsAdmin || isMe
            ? await _context.Groups
                .Where(g => !joinedIds.Contains(g.Id) && (me.IsAdmin || !g.IsPrivate))
                .OrderBy(g => g.Name)
                .ToListAsync()
            : new List<Group>();

        return View(new UserDetailsViewModel
        {
            User = user,
            AvailableGroups = availableGroups,
            IsMe = isMe,
            CanEdit = AccessService.CanEditProfile(me, user.Id),
            CanDelete = AccessService.CanDeleteProfile(me, user.Id),
            CanAddToAnyGroup = me.IsAdmin,
            ManagedGroupIds = await _access.ManagedGroupIdsAsync(me)
        });
    }

    // ---------- Create: the typed data lives in the session until "Save to database" ----------

    public async Task<IActionResult> Create()
    {
        if (!await MayWrite(null))
        {
            return Forbid();
        }

        var draft = HttpContext.Session.GetDraft<User>(DraftKeys.User(null));
        ViewBag.Draft = draft;
        var me = await _access.CurrentAsync();
        var forMe = me.ProfileId == null;
        ViewBag.ForMe = forMe;

        // An account creating its own profile starts with the account's email.
        var account = await _userManager.GetUserAsync(User);
        return View(draft?.Data ?? new User
        {
            BirthDate = new DateTime(2000, 1, 1),
            Email = forMe ? account?.Email ?? string.Empty : string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(User user, string? command, string? password)
    {
        if (!await MayWrite(null))
        {
            return Forbid();
        }

        var me = await _access.CurrentAsync();
        var forMe = me.ProfileId == null; // the signed-in account creates its own profile
        ViewBag.ForMe = forMe;
        var key = DraftKeys.User(null);
        var account = forMe ? await _userManager.GetUserAsync(User) : null;

        if (command == "draft")
        {
            HttpContext.Session.UpdateDraft(key, user);
            TempData["Info"] = "Draft saved in the session. Nothing has been written to the database yet.";
            return RedirectToAction(nameof(Create));
        }

        if (await _people.EmailTakenAsync(user.Email, exceptAccountId: account?.Id))
        {
            ModelState.AddModelError(nameof(user.Email), "A user with this email already exists.");
        }

        if (!forMe && string.IsNullOrEmpty(password))
        {
            ModelState.AddModelError("password", "Enter a password for the new user's account.");
        }

        if (!ModelState.IsValid)
        {
            // Keep what was typed so it is not lost while the errors are fixed (never the password).
            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, user);
            return View(user);
        }

        user.BirthDate = user.BirthDate.Date;

        if (forMe)
        {
            // The account gets its profile; from now on it signs in with the profile's email.
            await _people.AttachProfileAsync(account!, user);
            HttpContext.Session.RemoveDraft(key);
            TempData["Success"] = "Your profile has been created.";
            return RedirectToAction(nameof(Details), new { id = user.Id });
        }

        // The administrator adds a new person: profile + account with the User role.
        var errors = await _people.CreateAsync(user, password!);
        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError("password", error);
            }

            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, user);
            return View(user);
        }

        HttpContext.Session.RemoveDraft(key);
        TempData["Success"] = $"User created. They sign in as {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit: the record is copied from the DB into the session and edited there ----------

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        if (!await MayWrite(id))
        {
            return Forbid();
        }

        var key = DraftKeys.User(id);
        var draft = HttpContext.Session.GetDraft<User>(key);

        if (draft == null)
        {
            var user = await _context.UserProfiles.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            draft = HttpContext.Session.StartDraft(key, user);
        }

        ViewBag.Draft = draft;
        return View(draft.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, User user, string? command)
    {
        if (id != user.Id)
        {
            return NotFound();
        }

        if (!await MayWrite(id))
        {
            return Forbid();
        }

        var key = DraftKeys.User(id);
        var existing = await _context.UserProfiles.FirstOrDefaultAsync(u => u.Id == id);
        if (existing == null)
        {
            HttpContext.Session.RemoveDraft(key);
            return NotFound();
        }

        user.RegisteredAt = existing.RegisteredAt; // not part of the form

        if (command == "draft")
        {
            HttpContext.Session.UpdateDraft(key, user);
            TempData["Info"] = "Changes saved in the session. The database still has the old values.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (await _people.EmailTakenAsync(user.Email, id))
        {
            ModelState.AddModelError(nameof(user.Email), "A user with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, user);
            return View(user);
        }

        existing.FirstName = user.FirstName;
        existing.LastName = user.LastName;
        existing.Email = user.Email;
        existing.BirthDate = user.BirthDate.Date;
        existing.City = user.City;
        existing.Bio = user.Bio;
        await _context.SaveChangesAsync();

        // The account keeps the same email (login) and name as the profile.
        await _people.SyncAccountAsync(existing);

        HttpContext.Session.RemoveDraft(key);
        TempData["Success"] = "User updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Session draft helpers ----------

    /// <summary>Called by the form's autosave script while the user types.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoSave(int? id, User user)
    {
        if (!await MayWrite(id))
        {
            return Forbid();
        }

        if (id != null)
        {
            var registeredAt = await _context.UserProfiles
                .Where(u => u.Id == id)
                .Select(u => (DateTime?)u.RegisteredAt)
                .FirstOrDefaultAsync();
            if (registeredAt == null)
            {
                return NotFound();
            }

            user.Id = id.Value;
            user.RegisteredAt = registeredAt.Value;
        }

        HttpContext.Session.UpdateDraft(DraftKeys.User(id), user);
        return Json(new { savedAt = DateTime.Now.ToString("HH:mm:ss") });
    }

    /// <summary>Throws away the session draft; an edit form reloads the values from the database.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DiscardDraft(int? id)
    {
        if (!await MayWrite(id))
        {
            return Forbid();
        }

        HttpContext.Session.RemoveDraft(DraftKeys.User(id));
        TempData["Info"] = id == null ? "Draft cleared." : "Changes discarded. The form shows the data from the database.";
        return id == null ? RedirectToAction(nameof(Create)) : RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>Remote validation for the Email field.</summary>
    [AcceptVerbs("GET", "POST")]
    public async Task<IActionResult> CheckEmail(string email, int? id)
    {
        var me = await _access.CurrentAsync();
        if (id == 0)
        {
            id = null; // the create form posts Id = 0
        }

        var ownAccountId = me.ProfileId == null && id == null ? _userManager.GetUserId(User) : null;
        return await _people.EmailTakenAsync(email, id, ownAccountId)
            ? Json("A user with this email already exists.")
            : Json(true);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        if (!AccessService.CanDeleteProfile(await _access.CurrentAsync(), id.Value))
        {
            return Forbid();
        }

        var user = await _context.UserProfiles
            .Include(u => u.Memberships)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!AccessService.CanDeleteProfile(await _access.CurrentAsync(), id))
        {
            return Forbid();
        }

        if (await _context.UserProfiles.AnyAsync(u => u.Id == id))
        {
            // The person is deleted completely: account, profile, memberships and messages.
            await _people.DeleteAsync(id);
            HttpContext.Session.RemoveDraft(DraftKeys.User(id));
            TempData["Success"] = "User and their account deleted.";
        }

        return RedirectToAction(nameof(Index));
    }
}
