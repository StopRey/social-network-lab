using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public class GroupRepository : EfRepository<Group>, IGroupRepository
{
    public GroupRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<Group>> GetAllAsync(string? search = null, string? category = null)
    {
        var query = Set.AsNoTracking().Include(g => g.Memberships).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(g =>
                g.Name.Contains(term) ||
                g.Description.Contains(term) ||
                g.City.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(g => g.Category == category);
        }

        return await query.OrderBy(g => g.Name).ToListAsync();
    }

    public Task<Group?> GetWithMembersAsync(int id)
        => Set.AsNoTracking()
            .Include(g => g.Memberships).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id);

    public Task<bool> ExistsAsync(int id)
        => Set.AnyAsync(g => g.Id == id);
}
