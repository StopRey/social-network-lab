using BuildingBlocks.Persistence;
using MembershipsService.Data;
using MembershipsService.Models;
using Microsoft.EntityFrameworkCore;

namespace MembershipsService.Repositories;

public interface IMembershipRepository : IRepository<Membership>
{
    Task<List<Membership>> GetAllAsync(int? userId, int? groupId);

    Task<Membership?> GetAsync(int userId, int groupId);

    Task<List<MembershipCount>> CountAsync(bool byGroup);

    /// <summary>True if the user is the only Administrator of the group.</summary>
    Task<bool> IsLastAdministratorAsync(Membership membership);

    Task<int> RemoveByUserAsync(int userId);

    Task<int> RemoveByGroupAsync(int groupId);
}

public class MembershipRepository : EfRepository<Membership, MembershipsDbContext>, IMembershipRepository
{
    public MembershipRepository(MembershipsDbContext context)
        : base(context)
    {
    }

    public async Task<List<Membership>> GetAllAsync(int? userId, int? groupId)
    {
        var query = Set.AsNoTracking();
        if (userId.HasValue)
        {
            query = query.Where(m => m.UserId == userId);
        }

        if (groupId.HasValue)
        {
            query = query.Where(m => m.GroupId == groupId);
        }

        return await query.OrderBy(m => m.GroupId).ThenBy(m => m.JoinedAt).ToListAsync();
    }

    public Task<Membership?> GetAsync(int userId, int groupId)
        => Set.FirstOrDefaultAsync(m => m.UserId == userId && m.GroupId == groupId);

    public Task<List<MembershipCount>> CountAsync(bool byGroup)
        => byGroup
            ? Set.GroupBy(m => m.GroupId).Select(g => new MembershipCount(g.Key, g.Count())).ToListAsync()
            : Set.GroupBy(m => m.UserId).Select(g => new MembershipCount(g.Key, g.Count())).ToListAsync();

    public async Task<bool> IsLastAdministratorAsync(Membership membership)
        => membership.Role == GroupRoles.Administrator
            && await Set.CountAsync(m => m.GroupId == membership.GroupId && m.Role == GroupRoles.Administrator) == 1;

    public Task<int> RemoveByUserAsync(int userId)
        => Set.Where(m => m.UserId == userId).ExecuteDeleteAsync();

    public Task<int> RemoveByGroupAsync(int groupId)
        => Set.Where(m => m.GroupId == groupId).ExecuteDeleteAsync();
}
