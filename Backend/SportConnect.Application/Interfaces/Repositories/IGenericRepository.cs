namespace SportConnect.Application.Interfaces.Repositories;

public interface IGenericRepository<T> : IKeyedRepository<T, Guid> where T : class
{
}
