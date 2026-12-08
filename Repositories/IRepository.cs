namespace SocialNetwork.Repositories;

/// <summary>
/// Basic data access shared by every entity: find by key, add, remove and save.
/// Entity-specific queries live in the derived interfaces (IUserRepository, ...).
/// </summary>
public interface IRepository<TEntity> where TEntity : class
{
    /// <summary>Finds a tracked entity by its primary key (several values for a composite key).</summary>
    Task<TEntity?> FindAsync(params object[] keyValues);

    Task AddAsync(TEntity entity);

    void Remove(TEntity entity);

    /// <summary>Writes all pending changes (added, changed and removed entities) to the database.</summary>
    Task SaveChangesAsync();
}
