using System.ComponentModel.DataAnnotations;

namespace SocialNetwork.Models;

/// <summary>
/// A message in a group chat. RecipientId == null means a message for the whole group;
/// otherwise it is a private message seen only by the sender and the recipient.
/// </summary>
public class ChatMessage
{
    public const int MaxTextLength = 2000;

    public int Id { get; set; }

    public int GroupId { get; set; }

    public int SenderId { get; set; }

    public int? RecipientId { get; set; }

    [StringLength(MaxTextLength)]
    public string Text { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    // Optional attached file (stored outside wwwroot, served by ChatController.File)
    [StringLength(100)]
    public string? AttachmentStoredName { get; set; }

    [StringLength(255)]
    public string? AttachmentName { get; set; }

    [StringLength(100)]
    public string? AttachmentContentType { get; set; }

    public long? AttachmentSize { get; set; }

    public Group Group { get; set; } = null!;

    public User Sender { get; set; } = null!;

    public User? Recipient { get; set; }

    public bool IsPrivate => RecipientId != null;

    public bool HasAttachment => AttachmentStoredName != null;
}
