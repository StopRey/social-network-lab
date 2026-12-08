using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public interface IGroupRepository : IRepository<Group>
{
    /// <summary>All groups with their memberships, optionally filtered by text and category.</summary>
    Task<List<Group>> GetAllAsync(string? search = null, string? category = null);

    /// <summary>One group with its members, read-only.</summary>
    Task<Group?> GetWithMembersAsync(int id);

    Task<bool> ExistsAsync(int id);
}
