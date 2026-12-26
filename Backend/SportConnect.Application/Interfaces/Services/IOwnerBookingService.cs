using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.Services;

public interface IOwnerBookingService
{
    Task<IEnumerable<BookingDto>> GetOwnerBookingsAsync(Guid ownerId);
    Task<BookingDto> CreateOwnerBookingAsync(Guid ownerId, CreateOwnerBookingDto dto);
    Task<bool> UpdateBookingStatusAsync(Guid bookingId, Guid ownerId, string status, string? cancelReason = null);
    Task<OwnerDashboardStatsDto> GetOwnerDashboardStatsAsync(Guid ownerId);
}
