using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;

namespace SocialNetwork.Controllers;

/// <summary>Viewing is open to everyone; creating, editing and deleting need a signed-in account.</summary>
[Authorize]
public class GroupsController : Controller
{
    private readonly AppDbContext _context;

    public GroupsController(AppDbContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Groups.Include(g => g.Memberships).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(g =>
                EF.Functions.Like(g.Name, pattern) ||
                EF.Functions.Like(g.Category, pattern) ||
                EF.Functions.Like(g.City, pattern));
        }

        ViewBag.Search = search;
        var groups = await query.OrderBy(g => g.Name).ToListAsync();
        return View(groups);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var group = await _context.Groups
            .Include(g => g.Memberships)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
        {
            return NotFound();
        }

        var memberIds = group.Memberships.Select(m => m.UserId).ToList();
        var availableUsers = await _context.UserProfiles
            .Where(u => !memberIds.Contains(u.Id))
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync();

        return View(new GroupDetailsViewModel
        {
            Group = group,
            AvailableUsers = availableUsers
        });
    }

    // ---------- Create: the typed data lives in the session until "Save to database" ----------

    public IActionResult Create()
    {
        var draft = HttpContext.Session.GetDraft<Group>(DraftKeys.Group(null));
        var group = draft?.Data ?? new Group();
        ViewBag.Draft = draft;
        FillCategories(group.Category);
        return View(group);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Group group, string? command)
    {
        var key = DraftKeys.Group(null);

        if (command == "draft")
        {
            HttpContext.Session.UpdateDraft(key, group);
            TempData["Info"] = "Draft saved in the session. Nothing has been written to the database yet.";
            return RedirectToAction(nameof(Create));
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, group);
            FillCategories(group.Category);
            return View(group);
        }

        group.CreatedAt = DateTime.Now;
        _context.Groups.Add(group);
        await _context.SaveChangesAsync();

        HttpContext.Session.RemoveDraft(key);
        TempData["Success"] = "Group created.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Edit: the record is copied from the DB into the session and edited there ----------

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var key = DraftKeys.Group(id);
        var draft = HttpContext.Session.GetDraft<Group>(key);

        if (draft == null)
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);
            if (group == null)
            {
                return NotFound();
            }

            draft = HttpContext.Session.StartDraft(key, group);
        }

        ViewBag.Draft = draft;
        FillCategories(draft.Data.Category);
        return View(draft.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Group group, string? command)
    {
        if (id != group.Id)
        {
            return NotFound();
        }

        var key = DraftKeys.Group(id);
        var existing = await _context.Groups.FirstOrDefaultAsync(g => g.Id == id);
        if (existing == null)
        {
            HttpContext.Session.RemoveDraft(key);
            return NotFound();
        }

        group.CreatedAt = existing.CreatedAt; // not part of the form

        if (command == "draft")
        {
            HttpContext.Session.UpdateDraft(key, group);
            TempData["Info"] = "Changes saved in the session. The database still has the old values.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Draft = HttpContext.Session.UpdateDraft(key, group);
            FillCategories(group.Category);
            return View(group);
        }

        existing.Name = group.Name;
        existing.Description = group.Description;
        existing.Category = group.Category;
        existing.City = group.City;
        existing.IsPrivate = group.IsPrivate;
        await _context.SaveChangesAsync();

        HttpContext.Session.RemoveDraft(key);
        TempData["Success"] = "Group updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Session draft helpers ----------

    /// <summary>Called by the form's autosave script while the user types.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoSave(int? id, Group group)
    {
        if (id != null)
        {
            var createdAt = await _context.Groups
                .Where(g => g.Id == id)
                .Select(g => (DateTime?)g.CreatedAt)
                .FirstOrDefaultAsync();
            if (createdAt == null)
            {
                return NotFound();
            }

            group.Id = id.Value;
            group.CreatedAt = createdAt.Value;
        }

        HttpContext.Session.UpdateDraft(DraftKeys.Group(id), group);
        return Json(new { savedAt = DateTime.Now.ToString("HH:mm:ss") });
    }

    /// <summary>Throws away the session draft; an edit form reloads the values from the database.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DiscardDraft(int? id)
    {
        HttpContext.Session.RemoveDraft(DraftKeys.Group(id));
        TempData["Info"] = id == null ? "Draft cleared." : "Changes discarded. The form shows the data from the database.";
        return id == null ? RedirectToAction(nameof(Create)) : RedirectToAction(nameof(Edit), new { id });
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var group = await _context.Groups
            .Include(g => g.Memberships)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
        {
            return NotFound();
        }

        return View(group);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var group = await _context.Groups.FindAsync(id);
        if (group != null)
        {
            _context.Groups.Remove(group);
            await _context.SaveChangesAsync();
            HttpContext.Session.RemoveDraft(DraftKeys.Group(id));
            TempData["Success"] = "Group deleted.";
        }

        return RedirectToAction(nameof(Index));
    }

    private void FillCategories(string? selected = null)
    {
        ViewBag.Categories = new SelectList(DomainOptions.Categories, selected);
    }
}
