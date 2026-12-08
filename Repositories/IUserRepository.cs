using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public interface IUserRepository : IRepository<User>
{
    /// <summary>All profiles with their memberships, optionally filtered by name, email or city.</summary>
    Task<List<User>> GetAllAsync(string? search = null);

    /// <summary>One profile with its groups, read-only.</summary>
    Task<User?> GetWithGroupsAsync(int id);

    Task<bool> ExistsAsync(int id);

    /// <summary>True when another profile already uses this email.</summary>
    Task<bool> EmailTakenAsync(string email, int? exceptId = null);
}
