using SportConnect.Core.Entities;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Users;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationPublisher _publisher;

    public NotificationService(IUnitOfWork unitOfWork, INotificationPublisher publisher)
    {
        _unitOfWork = unitOfWork;
        _publisher = publisher;
    }

    public async Task<IEnumerable<NotificationDto>> GetUserNotificationsAsync(Guid userId)
    {
        var notifications = await _unitOfWork.Repository<Notification>()
            .FindAsync(n => n.UserId == userId);

        return notifications
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToList();
    }

    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        return await _unitOfWork.Repository<Notification>()
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        var notif = await _unitOfWork.Repository<Notification>().GetByIdAsync(notificationId);
        if (notif != null && notif.UserId == userId && !notif.IsRead)
        {
            notif.IsRead = true;
            _unitOfWork.Repository<Notification>().Update(notif);
            await _unitOfWork.CompleteAsync();
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var unread = (await _unitOfWork.Repository<Notification>()
            .FindAsync(n => n.UserId == userId && !n.IsRead))
            .ToList();

        if (unread.Count == 0)
        {
            return;
        }

        foreach (var notif in unread)
        {
            notif.IsRead = true;
            _unitOfWork.Repository<Notification>().Update(notif);
        }

        await _unitOfWork.CompleteAsync();
    }

    public async Task CreateNotificationAsync(Guid userId, string title, string message)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);

        var notif = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Notification>().AddAsync(notif);
        await _unitOfWork.CompleteAsync();

        // Push notification in real-time
        await _publisher.SendNotificationToUserAsync(userId, title);
    }
}
