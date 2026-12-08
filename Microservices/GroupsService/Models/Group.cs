namespace GroupsService.Models;

/// <summary>A group: the only entity this service owns.</summary>
public class Group
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public bool IsPrivate { get; set; }

    public DateTime CreatedAt { get; set; }
}
