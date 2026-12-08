using SocialNetwork.Services;

namespace SocialNetwork.Models;

public class GroupDetailsViewModel
{
    public Group Group { get; set; } = null!;

    /// <summary>Profiles that can be added (only filled when the current user may add members).</summary>
    public List<User> AvailableUsers { get; set; } = new();

    public CurrentUser Me { get; set; } = CurrentUser.Anonymous;

    /// <summary>The current user's role in this group, or null.</summary>
    public string? MyRole { get; set; }

    /// <summary>Edit/delete the group and change roles.</summary>
    public bool CanManage { get; set; }

    /// <summary>Roles the current user may give to new members (empty: cannot add members).</summary>
    public string[] AssignableRoles { get; set; } = [];

    /// <summary>The current user can join this public group themselves.</summary>
    public bool CanJoin { get; set; }
}
