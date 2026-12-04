namespace SportConnect.Application.Interfaces;

public interface IGenericRepository<T> : IKeyedRepository<T, Guid> where T : class
{
}
