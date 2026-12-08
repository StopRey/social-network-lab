using BuildingBlocks.Messaging;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.Models;

namespace UsersService.Repositories;

public interface IUserRepository : IRepository<UserProfile>
{
    Task<List<UserProfile>> GetAllAsync(string? search, string? city, IReadOnlyCollection<int>? ids);

    Task<bool> EmailTakenAsync(string email, int exceptId = 0);

    /// <summary>Deletes the profile and records UserDeleted in the outbox, in one SaveChanges.</summary>
    Task DeleteAsync(UserProfile user);
}

public class UserRepository : EfRepository<UserProfile, UsersDbContext>, IUserRepository
{
    public UserRepository(UsersDbContext context)
        : base(context)
    {
    }

    public async Task<List<UserProfile>> GetAllAsync(string? search, string? city, IReadOnlyCollection<int>? ids)
    {
        var query = Set.AsNoTracking();
        if (ids is { Count: > 0 })
        {
            query = query.Where(u => ids.Contains(u.Id));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.FirstName.ToLower().Contains(s)
                || u.LastName.ToLower().Contains(s)
                || u.Email.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            query = query.Where(u => u.City == city.Trim());
        }

        return await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
    }

    public Task<bool> EmailTakenAsync(string email, int exceptId = 0)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Set.AnyAsync(u => u.Email == normalized && u.Id != exceptId);
    }

    public async Task DeleteAsync(UserProfile user)
    {
        Set.Remove(user);
        Context.OutboxMessages.Add(OutboxMessage.From(EventTypes.UserDeleted, new UserDeleted(user.Id)));
        await Context.SaveChangesAsync();
    }
}
