using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;
using SocialNetwork.Models;

namespace SocialNetwork.Repositories;

public class UserRepository : EfRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<User>> GetAllAsync(string? search = null)
    {
        var query = Set.AsNoTracking().Include(u => u.Memberships).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FirstName.Contains(term) ||
                u.LastName.Contains(term) ||
                u.Email.Contains(term) ||
                u.City.Contains(term));
        }

        return await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
    }

    public Task<User?> GetWithGroupsAsync(int id)
        => Set.AsNoTracking()
            .Include(u => u.Memberships).ThenInclude(m => m.Group)
            .FirstOrDefaultAsync(u => u.Id == id);

    public Task<bool> ExistsAsync(int id)
        => Set.AnyAsync(u => u.Id == id);

    public Task<bool> EmailTakenAsync(string email, int? exceptId = null)
        => Set.AnyAsync(u => u.Email == email && u.Id != exceptId);
}
