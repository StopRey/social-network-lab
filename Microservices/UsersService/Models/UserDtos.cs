using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Validation;

namespace UsersService.Models;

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
    DateTime RegisteredAt);

/// <summary>Data for creating or replacing a user profile.</summary>
public class UserRequest
{
    // Letters (Latin and Ukrainian), spaces, apostrophes and hyphens.
    public const string NamePattern = @"^[A-Za-zА-Яа-яІіЇїЄєҐґ][A-Za-zА-Яа-яІіЇїЄєҐґ'’ \-]*$";

    /// <example>Iryna</example>
    [Required(ErrorMessage = "Enter a first name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be 2 to 50 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "First name can contain only letters, spaces, ' and -")]
    public string FirstName { get; set; } = string.Empty;

    /// <example>Shevchuk</example>
    [Required(ErrorMessage = "Enter a last name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 50 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "Last name can contain only letters, spaces, ' and -")]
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
    [RegularExpression(NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    public string City { get; set; } = string.Empty;

    /// <example>Frontend developer, likes hiking.</example>
    [StringLength(500, ErrorMessage = "Bio cannot be longer than 500 characters")]
    public string? Bio { get; set; }
}

public static class UserMapping
{
    public static UserDto ToDto(this UserProfile u)
        => new(u.Id, u.FirstName, u.LastName, u.FullName, u.Email, u.BirthDate, u.City, u.Bio, u.RegisteredAt);

    public static void Apply(this UserRequest r, UserProfile u)
    {
        u.FirstName = r.FirstName.Trim();
        u.LastName = r.LastName.Trim();
        u.Email = r.Email.Trim().ToLowerInvariant();
        u.BirthDate = r.BirthDate!.Value;
        u.City = r.City.Trim();
        u.Bio = string.IsNullOrWhiteSpace(r.Bio) ? null : r.Bio.Trim();
    }
}
