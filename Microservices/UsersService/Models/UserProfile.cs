namespace UsersService.Models;

/// <summary>A user profile: the only entity this service owns.</summary>
public class UserProfile
{
    public int Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public string City { get; set; } = string.Empty;

    public string? Bio { get; set; }

    public DateTime RegisteredAt { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}
