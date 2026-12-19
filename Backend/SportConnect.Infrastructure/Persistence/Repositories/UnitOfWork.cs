using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.Interfaces.Repositories;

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

    public IReadRepository<TEntity> ReadRepository<TEntity>() where TEntity : class
    {
        var key = (typeof(TEntity), typeof(IReadRepository<TEntity>));
        if (!_repositories.TryGetValue(key, out var instance))
        {
            instance = new ReadOnlyRepository<TEntity>(_context);
            _repositories[key] = instance;
        }

        return (IReadRepository<TEntity>)instance;
    }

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
        if (!_context.Database.IsRelational())
        {
            return;
        }

        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task AcquireAppLockAsync(string resourceName, int timeoutMs = 10000)
    {
        if (!_context.Database.IsRelational())
        {
            return;
        }

        var connection = _context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await _context.Database.OpenConnectionAsync();
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _transaction?.GetDbTransaction();
        command.CommandText = "EXEC @Result = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = @LockTimeout;";

        var resultParam = command.CreateParameter();
        resultParam.ParameterName = "@Result";
        resultParam.DbType = DbType.Int32;
        resultParam.Direction = ParameterDirection.Output;
        command.Parameters.Add(resultParam);

        var resourceParam = command.CreateParameter();
        resourceParam.ParameterName = "@Resource";
        resourceParam.DbType = DbType.String;
        resourceParam.Size = 255;
        resourceParam.Value = resourceName;
        command.Parameters.Add(resourceParam);

        var timeoutParam = command.CreateParameter();
        timeoutParam.ParameterName = "@LockTimeout";
        timeoutParam.DbType = DbType.Int32;
        timeoutParam.Value = timeoutMs;
        command.Parameters.Add(timeoutParam);

        await command.ExecuteNonQueryAsync();
        var lockResult = resultParam.Value is int code ? code : Convert.ToInt32(resultParam.Value);
        if (lockResult < 0)
        {
            throw new InvalidOperationException($"Failed to acquire SQL app lock '{resourceName}' (code {lockResult}).");
        }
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
