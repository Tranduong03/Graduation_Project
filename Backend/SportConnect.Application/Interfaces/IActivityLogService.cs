namespace SportConnect.Application.Interfaces;

public interface IActivityLogService
{
    Task LogAsync(
        Guid actorId,
        string actorRole,
        string action,
        string targetType,
        string targetId,
        object? oldValue = null,
        object? newValue = null);
}
