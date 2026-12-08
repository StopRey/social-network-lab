using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Models.Chat;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

/// <summary>Group chat pages, messages with files and file downloads. Members of the group only.</summary>
[Authorize]
public class ChatController : Controller
{
    public const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

    private static readonly string[] AllowedExtensions =
    [
        ".jpg", ".jpeg", ".png", ".gif", ".webp",
        ".pdf", ".txt", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip"
    ];

    private readonly AppDbContext _context;
    private readonly ChatService _chat;
    private readonly IWebHostEnvironment _environment;

    public ChatController(AppDbContext context, ChatService chat, IWebHostEnvironment environment)
    {
        _context = context;
        _chat = chat;
        _environment = environment;
    }

    /// <summary>Files are kept outside wwwroot, so they can be downloaded only through File().</summary>
    private string UploadFolder => Path.Combine(_environment.ContentRootPath, "App_Data", "chat-uploads");

    // GET /Chat: the chats of the groups the user is a member of
    public async Task<IActionResult> Index()
    {
        var me = await _chat.GetProfileAsync(User);
        var model = new ChatIndexViewModel { Me = me };
        if (me == null)
        {
            return View(model);
        }

        var groups = await _context.Groups
            .Where(g => g.Memberships.Any(m => m.UserId == me.Id))
            .Include(g => g.Memberships)
            .OrderBy(g => g.Name)
            .ToListAsync();

        foreach (var group in groups)
        {
            var last = (await _chat.GetHistoryAsync(group.Id, me.Id, take: 1)).FirstOrDefault();
            model.Chats.Add(new ChatListItem { Group = group, MemberCount = group.Memberships.Count, LastMessage = last });
        }

        return View(model);
    }

    // GET /Chat/Group/5
    public async Task<IActionResult> Group(int id)
    {
        var group = await _context.Groups
            .Include(g => g.Memberships).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);
        if (group == null)
        {
            return NotFound();
        }

        var me = await _chat.GetProfileAsync(User);
        if (me == null || group.Memberships.All(m => m.UserId != me.Id))
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            ViewBag.HasProfile = me != null;
            return View("NoAccess", group);
        }

        var memberIds = group.Memberships.Select(m => m.UserId).ToList();
        var linked = await _context.Users
            .Where(a => a.ProfileId != null && memberIds.Contains(a.ProfileId.Value))
            .Select(a => a.ProfileId!.Value)
            .ToListAsync();

        return View(new ChatPageViewModel
        {
            Group = group,
            Me = me,
            Members = group.Memberships
                .OrderBy(m => m.User.LastName)
                .Select(m => new ChatMemberItem
                {
                    ProfileId = m.UserId,
                    Name = m.User.FullName,
                    Role = m.Role,
                    HasAccount = linked.Contains(m.UserId)
                })
                .ToList(),
            History = await _chat.GetHistoryAsync(group.Id, me.Id),
            MaxFileSize = MaxFileSize,
            AllowedExtensions = string.Join(",", AllowedExtensions)
        });
    }

    // POST /Chat/SendFile: a message with an attached file (text messages go through the hub)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxFileSize + 1024 * 1024)]
    public async Task<IActionResult> SendFile(int groupId, string? text, int? recipientId, IFormFile? file)
    {
        var me = await _chat.GetProfileAsync(User);
        if (me == null || !await _chat.IsMemberAsync(groupId, me.Id))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "Only members of this group can use its chat." });
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "Choose a file." });
        }

        if (file.Length > MaxFileSize)
        {
            return BadRequest(new { error = $"The file is too large (max {MaxFileSize / 1024 / 1024} MB)." });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new { error = $"Files of type {extension} are not allowed." });
        }

        // The content type comes from the extension, not from what the browser claims.
        new FileExtensionContentTypeProvider().TryGetContentType("x" + extension, out var contentType);

        Directory.CreateDirectory(UploadFolder);
        var storedName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(UploadFolder, storedName);
        await using (var stream = System.IO.File.Create(path))
        {
            await file.CopyToAsync(stream);
        }

        try
        {
            var attachment = new ChatAttachment(storedName, Path.GetFileName(file.FileName), contentType ?? "application/octet-stream", file.Length);
            var message = await _chat.SendAsync(groupId, me.Id, recipientId, text, attachment);
            return Json(message);
        }
        catch (ChatException ex)
        {
            System.IO.File.Delete(path);
            return BadRequest(new { error = ex.Message });
        }
    }

    // GET /Chat/File/12: an attached file, only for people who can see the message
    public async Task<IActionResult> File(int id, bool download = false)
    {
        var me = await _chat.GetProfileAsync(User);
        if (me == null)
        {
            return Forbid();
        }

        var message = await _chat.FindVisibleAsync(id, me.Id);
        if (message?.AttachmentStoredName == null)
        {
            return NotFound();
        }

        var path = Path.Combine(UploadFolder, message.AttachmentStoredName);
        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        var contentType = message.AttachmentContentType ?? "application/octet-stream";
        var inline = !download && contentType.StartsWith("image/");
        return inline
            ? PhysicalFile(path, contentType)
            : PhysicalFile(path, contentType, message.AttachmentName ?? "file");
    }
}
