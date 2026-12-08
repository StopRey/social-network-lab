using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Persistence;

/// <summary>Entity Framework Core implementation of <see cref="IRepository{TEntity}"/> over the service's own database.</summary>
public class EfRepository<TEntity, TContext> : IRepository<TEntity>
    where TEntity : class
    where TContext : DbContext
{
    protected readonly TContext Context;
    protected readonly DbSet<TEntity> Set;

    public EfRepository(TContext context)
    {
        Context = context;
        Set = context.Set<TEntity>();
    }

    public async Task<TEntity?> FindAsync(params object[] keyValues) => await Set.FindAsync(keyValues);

    public async Task AddAsync(TEntity entity) => await Set.AddAsync(entity);

    public void Remove(TEntity entity) => Set.Remove(entity);

    public Task SaveChangesAsync() => Context.SaveChangesAsync();
}
