using System.ComponentModel.DataAnnotations;
using SocialNetwork.Validation;

namespace SocialNetwork.Models.Api;

/// <summary>A group as returned by the API.</summary>
public record GroupDto(
    int Id,
    string Name,
    string Description,
    string Category,
    string City,
    bool IsPrivate,
    DateTime CreatedAt,
    int MemberCount);

/// <summary>A group with its members.</summary>
public record GroupDetailsDto(
    int Id,
    string Name,
    string Description,
    string Category,
    string City,
    bool IsPrivate,
    DateTime CreatedAt,
    IReadOnlyList<GroupMemberDto> Members);

/// <summary>A member seen from the group.</summary>
public record GroupMemberDto(int UserId, string FullName, string Email, string Role, string? Note, DateTime JoinedAt);

/// <summary>Data for creating or replacing a group.</summary>
public class GroupRequest
{
    /// <example>Kyiv Runners</example>
    [Required(ErrorMessage = "Enter a group name")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be 3 to 100 characters long")]
    public string Name { get; set; } = string.Empty;

    /// <example>Morning runs along the Dnipro every weekend.</example>
    [Required(ErrorMessage = "Enter a description")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be 10 to 1000 characters long")]
    public string Description { get; set; } = string.Empty;

    /// <summary>One of: IT, Education, Hobby, Sport, Music, Travel.</summary>
    /// <example>Sport</example>
    [Required(ErrorMessage = "Choose a category")]
    [OneOf(typeof(DomainOptions), nameof(DomainOptions.Categories))]
    public string Category { get; set; } = string.Empty;

    /// <example>Kyiv</example>
    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    public string City { get; set; } = string.Empty;

    /// <example>false</example>
    public bool IsPrivate { get; set; }
}
