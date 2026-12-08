namespace SocialNetwork.Models.Admin;

/// <summary>One row of the account list in the admin panel.</summary>
public class AccountRow
{
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime RegisteredAt { get; set; }

    public IList<string> Roles { get; set; } = new List<string>();

    public string? ProfileName { get; set; }

    public int? ProfileId { get; set; }

    public bool IsLocked { get; set; }

    public bool IsCurrentUser { get; set; }
}

public class AdminIndexViewModel
{
    public List<AccountRow> Accounts { get; set; } = new();

    public string? Search { get; set; }

    public int TotalCount { get; set; }

    public int AdminCount { get; set; }

    public int LockedCount { get; set; }
}
