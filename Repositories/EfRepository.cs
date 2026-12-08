using Microsoft.EntityFrameworkCore;
using SocialNetwork.Data;

namespace SocialNetwork.Repositories;

/// <summary>Entity Framework Core implementation of <see cref="IRepository{TEntity}"/>.</summary>
public class EfRepository<TEntity> : IRepository<TEntity> where TEntity : class
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<TEntity> Set;

    public EfRepository(AppDbContext context)
    {
        Context = context;
        Set = context.Set<TEntity>();
    }

    public async Task<TEntity?> FindAsync(params object[] keyValues)
        => await Set.FindAsync(keyValues);

    public async Task AddAsync(TEntity entity)
        => await Set.AddAsync(entity);

    public void Remove(TEntity entity)
        => Set.Remove(entity);

    public Task SaveChangesAsync()
        => Context.SaveChangesAsync();
}
