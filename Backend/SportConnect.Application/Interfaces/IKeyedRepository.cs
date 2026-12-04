namespace SportConnect.Application.Interfaces;

public interface IKeyedRepository<T, TKey> : IReadRepository<T>, IWriteRepository<T>
    where T : class
    where TKey : notnull
{
    Task<T?> GetByIdAsync(TKey id);
}
