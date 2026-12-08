using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Validation;

namespace SocialNetwork.Models;

public class User
{
    // Letters (Latin and Ukrainian), spaces, apostrophes and hyphens.
    public const string NamePattern = @"^[A-Za-zА-Яа-яІіЇїЄєҐґ][A-Za-zА-Яа-яІіЇїЄєҐґ'’ \-]*$";

    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a first name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be 2 to 50 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "First name can contain only letters, spaces, ' and -")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a last name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 50 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "Last name can contain only letters, spaces, ' and -")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email")]
    [EmailAddress(ErrorMessage = "Invalid email")]
    [StringLength(100, ErrorMessage = "Email cannot be longer than 100 characters")]
    [Remote(action: "CheckEmail", controller: "Users", AdditionalFields = nameof(Id),
        ErrorMessage = "A user with this email already exists.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a date of birth")]
    [DataType(DataType.Date)]
    [AgeRange(13, 120, ErrorMessage = "The user must be between {1} and {2} years old")]
    [Display(Name = "Date of birth")]
    public DateTime BirthDate { get; set; }

    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Bio cannot be longer than 500 characters")]
    [Display(Name = "Bio")]
    public string? Bio { get; set; }

    [Display(Name = "Registered")]
    public DateTime RegisteredAt { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";
}
