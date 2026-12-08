namespace MembershipsService.Models;

/// <summary>
/// The User–Group link. UserId and GroupId point to entities of other services, so
/// there are no foreign keys: existence is checked over HTTP, and deletions arrive as events.
/// </summary>
public class Membership
{
    public int UserId { get; set; }

    public int GroupId { get; set; }

    public string Role { get; set; } = GroupRoles.Member;

    public string? Note { get; set; }

    public DateTime JoinedAt { get; set; }
}

public static class GroupRoles
{
    public const string Member = "Member";
    public const string Moderator = "Moderator";
    public const string Administrator = "Administrator";
}
