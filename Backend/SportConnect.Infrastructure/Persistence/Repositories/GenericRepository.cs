using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.Infrastructure.Persistence.Repositories;

public class ReadOnlyRepository<T> : IReadRepository<T> where T : class
{
    private readonly DbSet<T> _dbSet;

    public ReadOnlyRepository(MyDbContext context)
    {
        _dbSet = context.Set<T>();
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.AsNoTracking().ToListAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AsNoTracking().Where(predicate).ToListAsync();
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AsNoTracking().CountAsync(predicate);
    }
}

public class ReadWriteRepository<T> : IReadRepository<T>, IWriteRepository<T> where T : class
{
    protected readonly MyDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public ReadWriteRepository(MyDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.Where(predicate).ToListAsync();
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.CountAsync(predicate);
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public async Task AddRangeAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    public void Update(T entity)
    {
        DetachLocalDuplicateIfNeeded(entity);
        _dbSet.Update(entity);
    }

    public void Remove(T entity)
    {
        DetachLocalDuplicateIfNeeded(entity);
        _dbSet.Remove(entity);
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        var list = entities as IList<T> ?? entities.ToList();
        foreach (var entity in list)
        {
            DetachLocalDuplicateIfNeeded(entity);
        }
        _dbSet.RemoveRange(list);
    }

    private void DetachLocalDuplicateIfNeeded(T entity)
    {
        var primaryKey = _context.Model.FindEntityType(typeof(T))?.FindPrimaryKey();
        if (primaryKey == null)
        {
            return;
        }

        var incomingEntry = _context.Entry(entity);
        foreach (var trackedEntry in _context.ChangeTracker.Entries<T>())
        {
            if (ReferenceEquals(trackedEntry.Entity, entity))
            {
                continue;
            }

            var isSameKey = true;
            foreach (var keyProp in primaryKey.Properties)
            {
                var trackedVal = trackedEntry.Property(keyProp.Name).CurrentValue;
                var incomingVal = incomingEntry.Property(keyProp.Name).CurrentValue;
                if (!Equals(trackedVal, incomingVal))
                {
                    isSameKey = false;
                    break;
                }
            }

            if (isSameKey)
            {
                trackedEntry.State = EntityState.Detached;
            }
        }
    }
}

public class GenericRepository<T, TKey> : ReadWriteRepository<T>, IKeyedRepository<T, TKey>
    where T : class
    where TKey : notnull
{
    public GenericRepository(MyDbContext context) : base(context)
    {
    }

    public virtual async Task<T?> GetByIdAsync(TKey id)
    {
        return await _dbSet.FindAsync(id);
    }
}

public class GenericRepository<T> : GenericRepository<T, Guid>, IGenericRepository<T> where T : class
{
    public GenericRepository(MyDbContext context) : base(context)
    {
    }
}
