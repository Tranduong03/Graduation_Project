using SportConnect.Application.Interfaces;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.Infrastructure.Persistence.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly MyDbContext _context;
    private readonly Dictionary<(Type EntityType, Type? KeyType), object> _repositories = new();
    private Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? _transaction;

    public UnitOfWork(MyDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        var key = (typeof(TEntity), typeof(Guid));
        if (!_repositories.TryGetValue(key, out var instance))
        {
            instance = new GenericRepository<TEntity>(_context);
            _repositories[key] = instance;
        }

        return (IGenericRepository<TEntity>)instance;
    }

    public IKeyedRepository<TEntity, TKey> KeyedRepository<TEntity, TKey>()
        where TEntity : class
        where TKey : notnull
    {
        if (typeof(TKey) == typeof(Guid))
        {
            return (IKeyedRepository<TEntity, TKey>)Repository<TEntity>();
        }

        var key = (typeof(TEntity), typeof(TKey));
        if (!_repositories.TryGetValue(key, out var instance))
        {
            instance = new GenericRepository<TEntity, TKey>(_context);
            _repositories[key] = instance;
        }

        return (IKeyedRepository<TEntity, TKey>)instance;
    }

    public IReadRepository<TEntity> ReadRepository<TEntity>() where TEntity : class =>
        GetOrCreateReadWriteRepository<TEntity>();

    public IWriteRepository<TEntity> WriteRepository<TEntity>() where TEntity : class =>
        GetOrCreateReadWriteRepository<TEntity>();

    private ReadWriteRepository<TEntity> GetOrCreateReadWriteRepository<TEntity>() where TEntity : class
    {
        var key = (typeof(TEntity), (Type?)null);
        if (!_repositories.TryGetValue(key, out var instance))
        {
            instance = new ReadWriteRepository<TEntity>(_context);
            _repositories[key] = instance;
        }

        return (ReadWriteRepository<TEntity>)instance;
    }

    public async Task<int> CompleteAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        try
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
            }
        }
        finally
        {
            if (_transaction != null)
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }
    }

    public async Task RollbackTransactionAsync()
    {
        try
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
            }
        }
        finally
        {
            if (_transaction != null)
            {
                _transaction.Dispose();
                _transaction = null;
            }
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
