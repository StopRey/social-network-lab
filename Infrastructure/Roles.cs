namespace SocialNetwork.Infrastructure;

/// <summary>Role names used with [Authorize(Roles = ...)].</summary>
public static class Roles
{
    public const string Admin = "Admin";

    public const string User = "User";

    public static readonly string[] All = [Admin, User];
}
