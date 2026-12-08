using System.ComponentModel.DataAnnotations;
using SocialNetwork.Validation;

namespace SocialNetwork.Models.Account;

/// <summary>
/// Registration creates two linked records: the account used to sign in (email, password)
/// and the social network profile shown in the list of users (name, date of birth, city).
/// </summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "Enter a first name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be 2 to 50 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "First name can contain only letters, spaces, ' and -")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a last name")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 50 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "Last name can contain only letters, spaces, ' and -")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a date of birth")]
    [DataType(DataType.Date)]
    [AgeRange(13, 120, ErrorMessage = "You must be between {1} and {2} years old")]
    [Display(Name = "Date of birth")]
    public DateTime? BirthDate { get; set; }

    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email")]
    [EmailAddress(ErrorMessage = "Invalid email")]
    [StringLength(100, ErrorMessage = "Email cannot be longer than 100 characters")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a password")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Repeat the password")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
