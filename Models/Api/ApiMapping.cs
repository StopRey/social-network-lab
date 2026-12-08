namespace SocialNetwork.Models.Api;

/// <summary>Converts entities to the DTOs returned by the REST API, and requests to entities.</summary>
public static class ApiMapping
{
    public static UserDto ToDto(this User u) => new(
        u.Id, u.FirstName, u.LastName, u.FullName, u.Email,
        DateOnly.FromDateTime(u.BirthDate), u.City, u.Bio, u.RegisteredAt, u.Memberships.Count);

    public static UserDetailsDto ToDetailsDto(this User u) => new(
        u.Id, u.FirstName, u.LastName, u.FullName, u.Email,
        DateOnly.FromDateTime(u.BirthDate), u.City, u.Bio, u.RegisteredAt,
        u.Memberships
            .OrderBy(m => m.Group.Name)
            .Select(m => new UserGroupDto(m.GroupId, m.Group.Name, m.Group.Category, m.Role, m.Note, m.JoinedAt))
            .ToList());

    public static GroupDto ToDto(this Group g) => new(
        g.Id, g.Name, g.Description, g.Category, g.City, g.IsPrivate, g.CreatedAt, g.Memberships.Count);

    public static GroupDetailsDto ToDetailsDto(this Group g) => new(
        g.Id, g.Name, g.Description, g.Category, g.City, g.IsPrivate, g.CreatedAt,
        g.Memberships
            .OrderBy(m => m.User.LastName).ThenBy(m => m.User.FirstName)
            .Select(m => new GroupMemberDto(m.UserId, m.User.FullName, m.User.Email, m.Role, m.Note, m.JoinedAt))
            .ToList());

    public static MembershipDto ToDto(this Membership m) => new(
        m.UserId, m.User.FullName, m.GroupId, m.Group.Name, m.Role, m.Note, m.JoinedAt);

    /// <summary>Copies the request into a new or existing profile, trimming the text fields.</summary>
    public static void ApplyTo(this UserRequest r, User u)
    {
        u.FirstName = r.FirstName.Trim();
        u.LastName = r.LastName.Trim();
        u.Email = r.Email.Trim();
        u.BirthDate = r.BirthDate!.Value.ToDateTime(TimeOnly.MinValue);
        u.City = r.City.Trim();
        u.Bio = string.IsNullOrWhiteSpace(r.Bio) ? null : r.Bio.Trim();
    }

    public static void ApplyTo(this GroupRequest r, Group g)
    {
        g.Name = r.Name.Trim();
        g.Description = r.Description.Trim();
        g.Category = r.Category;
        g.City = r.City.Trim();
        g.IsPrivate = r.IsPrivate;
    }
}
