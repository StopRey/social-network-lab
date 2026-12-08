using System.ComponentModel.DataAnnotations;
using SocialNetwork.Validation;

namespace SocialNetwork.Models.Api;

/// <summary>A user's membership in a group.</summary>
public record MembershipDto(
    int UserId,
    string UserName,
    int GroupId,
    string GroupName,
    string Role,
    string? Note,
    DateTime JoinedAt);

/// <summary>Adds a user to a group.</summary>
public class MembershipCreateRequest
{
    /// <example>3</example>
    [Required]
    [Range(1, int.MaxValue)]
    public int? UserId { get; set; }

    /// <example>2</example>
    [Required]
    [Range(1, int.MaxValue)]
    public int? GroupId { get; set; }

    /// <summary>One of: Member, Moderator, Administrator.</summary>
    /// <example>Member</example>
    [Required(ErrorMessage = "Choose a role")]
    [OneOf(typeof(DomainOptions), nameof(DomainOptions.GroupRoles))]
    public string Role { get; set; } = "Member";

    /// <example>Joined after the spring meetup</example>
    [StringLength(200, ErrorMessage = "Note cannot be longer than 200 characters")]
    public string? Note { get; set; }
}

/// <summary>Changes the role and note of an existing membership.</summary>
public class MembershipUpdateRequest
{
    /// <summary>One of: Member, Moderator, Administrator.</summary>
    /// <example>Moderator</example>
    [Required(ErrorMessage = "Choose a role")]
    [OneOf(typeof(DomainOptions), nameof(DomainOptions.GroupRoles))]
    public string Role { get; set; } = "Member";

    /// <example>Helps with the events</example>
    [StringLength(200, ErrorMessage = "Note cannot be longer than 200 characters")]
    public string? Note { get; set; }
}
