using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Validation;

namespace GroupsService.Models;

/// <summary>A group as returned by the API.</summary>
public record GroupDto(int Id, string Name, string Description, string Category, string City, bool IsPrivate, DateTime CreatedAt);

/// <summary>Data for replacing a group.</summary>
public class GroupRequest
{
    public const string CityPattern = @"^[A-Za-zА-Яа-яІіЇїЄєҐґ][A-Za-zА-Яа-яІіЇїЄєҐґ'’ \-]*$";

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
    [OneOf("IT", "Education", "Hobby", "Sport", "Music", "Travel")]
    public string Category { get; set; } = string.Empty;

    /// <example>Kyiv</example>
    [Required(ErrorMessage = "Enter a city")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "City must be 2 to 80 characters long")]
    [RegularExpression(CityPattern, ErrorMessage = "City can contain only letters, spaces, ' and -")]
    public string City { get; set; } = string.Empty;

    /// <example>false</example>
    public bool IsPrivate { get; set; }
}

/// <summary>Data for creating a group: the group plus the user who founds it.</summary>
public class GroupCreateRequest : GroupRequest
{
    /// <summary>Id of the user who creates the group; MembershipsService makes them the group Administrator.</summary>
    /// <example>2</example>
    [Required(ErrorMessage = "Enter the founder's user id")]
    [Range(1, int.MaxValue)]
    public int? FounderUserId { get; set; }
}

public static class GroupMapping
{
    public static GroupDto ToDto(this Group g)
        => new(g.Id, g.Name, g.Description, g.Category, g.City, g.IsPrivate, g.CreatedAt);

    public static void Apply(this GroupRequest r, Group g)
    {
        g.Name = r.Name.Trim();
        g.Description = r.Description.Trim();
        g.Category = r.Category;
        g.City = r.City.Trim();
        g.IsPrivate = r.IsPrivate;
    }
}
