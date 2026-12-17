namespace SportConnect.Application.Interfaces.External;

public interface INotificationPublisher
{
    Task SendNotificationToUserAsync(Guid userId, string message);
}
