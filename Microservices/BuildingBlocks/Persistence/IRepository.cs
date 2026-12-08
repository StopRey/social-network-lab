namespace BuildingBlocks.Persistence;

/// <summary>Basic data access of one entity (Repository pattern, as in lab 5).</summary>
public interface IRepository<TEntity> where TEntity : class
{
    Task<TEntity?> FindAsync(params object[] keyValues);

    Task AddAsync(TEntity entity);

    void Remove(TEntity entity);

    Task SaveChangesAsync();
}
