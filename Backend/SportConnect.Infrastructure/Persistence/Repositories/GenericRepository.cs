using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Infrastructure.Persistence.Repositories;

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
        _dbSet.Update(entity);
    }

    public void Remove(T entity)
    {
        _dbSet.Remove(entity);
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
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
