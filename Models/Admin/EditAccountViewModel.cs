using System.ComponentModel.DataAnnotations;

namespace SocialNetwork.Models.Admin;

public class EditAccountViewModel
{
    public string Id { get; set; } = string.Empty;

    // Name and email belong to the person's profile and are changed there (shown read-only here).
    [Display(Name = "Name")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Roles")]
    public List<string> SelectedRoles { get; set; } = new();

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string? NewPassword { get; set; }

    public int? ProfileId { get; set; }

    public DateTime RegisteredAt { get; set; }

    public bool IsCurrentUser { get; set; }
}
