using SocialNetwork.Services;

namespace SocialNetwork.Models.Chat;

public class ChatMemberItem
{
    public int ProfileId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}

public class ChatPageViewModel
{
    public Group Group { get; set; } = null!;

    public User Me { get; set; } = null!;

    public List<ChatMemberItem> Members { get; set; } = new();

    public List<ChatMessageDto> History { get; set; } = new();

    public long MaxFileSize { get; set; }

    public string AllowedExtensions { get; set; } = string.Empty;
}

public class ChatListItem
{
    public Group Group { get; set; } = null!;

    public int MemberCount { get; set; }

    public ChatMessageDto? LastMessage { get; set; }
}

public class ChatIndexViewModel
{
    public User? Me { get; set; }

    public List<ChatListItem> Chats { get; set; } = new();
}
