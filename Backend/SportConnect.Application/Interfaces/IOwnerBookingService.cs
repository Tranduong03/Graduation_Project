using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces;

public interface IOwnerBookingService
{
    Task<IEnumerable<BookingDto>> GetOwnerBookingsAsync(Guid ownerId);
    Task<bool> UpdateBookingStatusAsync(Guid bookingId, Guid ownerId, string status);
    Task<OwnerDashboardStatsDto> GetOwnerDashboardStatsAsync(Guid ownerId);
}
