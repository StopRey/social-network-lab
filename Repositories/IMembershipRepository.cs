using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public interface IMembershipRepository : IRepository<Membership>
{
    /// <summary>Memberships with user and group names, optionally only of one user and/or one group.</summary>
    Task<List<Membership>> GetAllAsync(int? userId = null, int? groupId = null);

    /// <summary>One membership with user and group, tracked so it can be changed and saved.</summary>
    Task<Membership?> GetAsync(int userId, int groupId);

    Task<bool> ExistsAsync(int userId, int groupId);
}
