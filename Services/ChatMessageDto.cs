namespace SocialNetwork.Services;

/// <summary>What the browser receives for one chat message (as JSON).</summary>
public class ChatMessageDto
{
    public int Id { get; set; }

    public int GroupId { get; set; }

    public int SenderId { get; set; }

    public string SenderName { get; set; } = string.Empty;

    public int? RecipientId { get; set; }

    public string? RecipientName { get; set; }

    public bool IsPrivate { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public ChatAttachmentDto? Attachment { get; set; }
}

public class ChatAttachmentDto
{
    public string Url { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long Size { get; set; }

    public bool IsImage { get; set; }
}

/// <summary>A file already saved to disk, to be attached to a new message.</summary>
public record ChatAttachment(string StoredName, string OriginalName, string ContentType, long Size);

/// <summary>A rule of the chat was broken (shown to the user as is).</summary>
public class ChatException(string message) : Exception(message);
