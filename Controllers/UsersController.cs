using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;

namespace SocialNetwork.Controllers;

/// <summary>Viewing is open to everyone; creating, editing and deleting need a signed-in account.</summary>
[Authorize]
public class UsersController : Controller
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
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

        var joinedIds = user.Memberships.Select(m => m.GroupId).ToList();
        var availableGroups = await _context.Groups
            .Where(g => !joinedIds.Contains(g.Id))
            .OrderBy(g => g.Name)
            .ToListAsync();

        return View(new UserDetailsViewModel
        {
            User = user,
            AvailableGroups = availableGroups
        });
    }

    // ---------- Create: the typed data lives in the session until "Save to database" ----------

    public IActionResult Create()
    {
        var draft = HttpContext.Session.GetDraft<User>(DraftKeys.User(null));
        ViewBag.Draft = draft;
        return View(draft?.Data ?? new User { BirthDate = new DateTime(2000, 1, 1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(User user, string? command)
    {
        var key = DraftKeys.User(null);

        if (command == "draft")
        {
            HttpContext.Session.UpdateDraft(key, user);
            TempData["Info"] = "Draft saved in the session. Nothing has been written to the database yet.";
            return RedirectToAction(nameof(Create));
        }

        if (await EmailTaken(user.Email))
        {
            ModelState.AddModelError(nameof(user.Email), "A user with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            // Keep what was typed so it is not lost while the errors are fixed.
            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, user);
            return View(user);
        }

        user.RegisteredAt = DateTime.Now;
        user.BirthDate = user.BirthDate.Date;
        _context.UserProfiles.Add(user);
        await _context.SaveChangesAsync();

        HttpContext.Session.RemoveDraft(key);
        TempData["Success"] = "User created.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit: the record is copied from the DB into the session and edited there ----------

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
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

        if (await EmailTaken(user.Email, id))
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
    public IActionResult DiscardDraft(int? id)
    {
        HttpContext.Session.RemoveDraft(DraftKeys.User(id));
        TempData["Info"] = id == null ? "Draft cleared." : "Changes discarded. The form shows the data from the database.";
        return id == null ? RedirectToAction(nameof(Create)) : RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>Remote validation for the Email field.</summary>
    [AcceptVerbs("GET", "POST")]
    public async Task<IActionResult> CheckEmail(string email, int? id)
    {
        return await EmailTaken(email, id)
            ? Json("A user with this email already exists.")
            : Json(true);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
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
        var user = await _context.UserProfiles.FindAsync(id);
        if (user != null)
        {
            _context.UserProfiles.Remove(user);
            await _context.SaveChangesAsync();
            HttpContext.Session.RemoveDraft(DraftKeys.User(id));
            TempData["Success"] = "User deleted.";
        }

        return RedirectToAction(nameof(Index));
    }

    private Task<bool> EmailTaken(string email, int? exceptId = null)
    {
        return _context.UserProfiles.AnyAsync(u => u.Email == email && u.Id != exceptId);
    }
}
