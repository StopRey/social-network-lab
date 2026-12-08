using System.ComponentModel.DataAnnotations;
using SocialNetwork.Validation;

namespace SocialNetwork.Models.Api;

/// <summary>A user profile as returned by the API.</summary>
public record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    DateOnly BirthDate,
    string City,
    string? Bio,
    DateTime RegisteredAt,
    int GroupCount);

/// <summary>A user profile with the groups the user belongs to.</summary>
public record UserDetailsDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    DateOnly BirthDate,
    string City,
    string? Bio,
    DateTime RegisteredAt,
    IReadOnlyList<UserGroupDto> Groups);

/// <summary>A group seen from one of its members.</summary>
public record UserGroupDto(int GroupId, string GroupName, string Category, string Role, string? Note, DateTime JoinedAt);

/// <summary>Data for creating or replacing a user profile.</summary>
public class UserRequest
{
    /// <example>Iryna</example>
    [Required(ErrorMessage = "Enter a first name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be 2 to 50 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "First name can contain only letters, spaces, ' and -")]
    public string FirstName { get; set; } = string.Empty;

    /// <example>Shevchuk</example>
    [Required(ErrorMessage = "Enter a last name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 50 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "Last name can contain only letters, spaces, ' and -")]
    public string LastName { get; set; } = string.Empty;

    /// <example>iryna.shevchuk@example.com</example>
    [Required(ErrorMessage = "Enter an email")]
    [EmailAddress(ErrorMessage = "Invalid email")]
    [StringLength(100, ErrorMessage = "Email cannot be longer than 100 characters")]
    public string Email { get; set; } = string.Empty;

    /// <example>2001-04-17</example>
    [Required(ErrorMessage = "Enter a date of birth")]
    [AgeRange(13, 120, ErrorMessage = "The user must be between {1} and {2} years old")]
    public DateOnly? BirthDate { get; set; }

    /// <example>Lviv</example>
    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    public string City { get; set; } = string.Empty;

    /// <example>Frontend developer, likes hiking.</example>
    [StringLength(500, ErrorMessage = "Bio cannot be longer than 500 characters")]
    public string? Bio { get; set; }
}

/// <summary>Data for adding a new person: the profile plus the password of their account.</summary>
public class UserCreateRequest : UserRequest
{
    /// <summary>The person signs in with the email and this password.</summary>
    /// <example>iryna2026</example>
    [Required(ErrorMessage = "Enter a password")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
    public string Password { get; set; } = string.Empty;
}
