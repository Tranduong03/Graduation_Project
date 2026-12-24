using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SportConnect.API.Hubs;

/// <summary>
/// SignalR Hub đồng bộ trạng thái lưới giờ đặt sân realtime theo từng cơ sở & ngày.
/// Cho phép cả khách chưa đăng nhập tham gia nhóm để xem lưới giờ cập nhật tức thì.
/// </summary>
[AllowAnonymous]
public class BookingHub : Hub
{
    public static string BuildGroupName(Guid venueId, string date)
        => $"venue:{venueId:D}:{date}";

    public async Task JoinVenueDateGroup(Guid venueId, string date)
    {
        if (venueId == Guid.Empty || string.IsNullOrWhiteSpace(date))
        {
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, BuildGroupName(venueId, date.Trim()));
    }

    public async Task LeaveVenueDateGroup(Guid venueId, string date)
    {
        if (venueId == Guid.Empty || string.IsNullOrWhiteSpace(date))
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, BuildGroupName(venueId, date.Trim()));
    }
}
