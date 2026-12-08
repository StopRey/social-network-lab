using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SocialNetwork.Models;

/// <summary>
/// An account that can sign in (ASP.NET Core Identity).
/// Not the same as <see cref="User"/>, which is a profile in the social network data.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    [PersonalData]
    public string DisplayName { get; set; } = string.Empty;

    public DateTime RegisteredAt { get; set; }

    /// <summary>
    /// The social network profile this account acts as (used for group chats:
    /// only members of a group may open its chat). Linked by email on registration
    /// or by an administrator in the admin panel.
    /// </summary>
    public int? ProfileId { get; set; }

    public User? Profile { get; set; }
}
