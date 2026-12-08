using System.ComponentModel.DataAnnotations;
using SocialNetwork.Validation;

namespace SocialNetwork.Models;

public class Group
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a group name")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be 3 to 100 characters long")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a description")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Description must be 10 to 1000 characters long")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a category")]
    [StringLength(50)]
    [OneOf(typeof(DomainOptions), nameof(DomainOptions.Categories))]
    [Display(Name = "Category")]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(User.NamePattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [Display(Name = "Private group")]
    public bool IsPrivate { get; set; }

    [Display(Name = "Created")]
    public DateTime CreatedAt { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
}
