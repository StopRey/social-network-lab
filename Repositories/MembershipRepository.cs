using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public class MembershipRepository : EfRepository<Membership>, IMembershipRepository
{
    public MembershipRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<Membership>> GetAllAsync(int? userId = null, int? groupId = null)
    {
        var query = Set.AsNoTracking()
            .Include(m => m.User)
            .Include(m => m.Group)
            .AsQueryable();

        if (userId != null)
        {
            query = query.Where(m => m.UserId == userId);
        }

        if (groupId != null)
        {
            query = query.Where(m => m.GroupId == groupId);
        }

        return await query.OrderBy(m => m.Group.Name).ThenBy(m => m.User.LastName).ToListAsync();
    }

    public Task<Membership?> GetAsync(int userId, int groupId)
        => Set.Include(m => m.User)
            .Include(m => m.Group)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.GroupId == groupId);

    public Task<bool> ExistsAsync(int userId, int groupId)
        => Set.AnyAsync(m => m.UserId == userId && m.GroupId == groupId);
}
