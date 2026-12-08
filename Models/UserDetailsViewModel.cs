namespace SocialNetwork.Models;

public class UserDetailsViewModel
{
    public User User { get; set; } = null!;

    /// <summary>Groups offered in the add/join form (all for the site admin, public ones for the user).</summary>
    public List<Group> AvailableGroups { get; set; } = new();

    /// <summary>This is the profile of the signed-in user.</summary>
    public bool IsMe { get; set; }

    public bool CanEdit { get; set; }

    public bool CanDelete { get; set; }

    /// <summary>The site administrator adds the user to any group with any role.</summary>
    public bool CanAddToAnyGroup { get; set; }

    /// <summary>Groups whose memberships the signed-in user may edit.</summary>
    public HashSet<int> ManagedGroupIds { get; set; } = new();
}
