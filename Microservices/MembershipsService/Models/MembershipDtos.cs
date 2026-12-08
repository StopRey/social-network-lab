using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Validation;

namespace MembershipsService.Models;

/// <summary>A membership with the user's and group's names, which come from UsersService and GroupsService.</summary>
public record MembershipDto(int UserId, string UserName, int GroupId, string GroupName, string Role, string? Note, DateTime JoinedAt);

/// <summary>How many memberships a user or a group has.</summary>
public record MembershipCount(int Id, int Count);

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
    [OneOf(GroupRoles.Member, GroupRoles.Moderator, GroupRoles.Administrator)]
    public string Role { get; set; } = GroupRoles.Member;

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
    [OneOf(GroupRoles.Member, GroupRoles.Moderator, GroupRoles.Administrator)]
    public string Role { get; set; } = GroupRoles.Member;

    /// <example>Helps with events</example>
    [StringLength(200, ErrorMessage = "Note cannot be longer than 200 characters")]
    public string? Note { get; set; }
}
