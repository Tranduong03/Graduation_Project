namespace SportConnect.Application.Interfaces.Repositories;

public interface IUnitOfWork : IDisposable
{
    // Tương thích ngược cho entity khóa Guid
    IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class;

    IKeyedRepository<TEntity, TKey> KeyedRepository<TEntity, TKey>()
        where TEntity : class
        where TKey : notnull;

    IReadRepository<TEntity> ReadRepository<TEntity>() where TEntity : class;
    IWriteRepository<TEntity> WriteRepository<TEntity>() where TEntity : class;

    Task<int> CompleteAsync();
    Task BeginTransactionAsync();
    Task AcquireAppLockAsync(string resourceName, int timeoutMs = 10000);
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
