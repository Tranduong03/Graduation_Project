using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

using System.Text.Json;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;

public class ActivityLogService : IActivityLogService
{
    private readonly MyDbContext _db;
    private readonly IClientInfoProvider _clientInfoProvider;

    public ActivityLogService(MyDbContext db, IClientInfoProvider clientInfoProvider)
    {
        _db = db;
        _clientInfoProvider = clientInfoProvider;
    }

    public async Task LogAsync(Guid actorId, string actorRole,
        string action, string targetType, string targetId,
        object? oldValue = null, object? newValue = null)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId    = actorId,
            ActorRole  = actorRole,
            Action     = action,
            TargetType = targetType,
            TargetId   = targetId,
            OldValue   = oldValue != null ? JsonSerializer.Serialize(oldValue) : string.Empty,
            NewValue   = newValue != null ? JsonSerializer.Serialize(newValue) : string.Empty,
            IpAddress  = _clientInfoProvider.GetIpAddress(),
            UserAgent  = _clientInfoProvider.GetUserAgent()
        });
        await _db.SaveChangesAsync();
    }
}
