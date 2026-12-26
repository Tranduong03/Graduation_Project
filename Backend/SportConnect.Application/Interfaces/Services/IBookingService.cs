using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.Services;

public interface IBookingService
{
    Task<List<CourtAvailabilityDto>> GetAvailabilityAsync(Guid venueId, DateTime date, Guid? currentUserId = null);
    Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingDto dto);
    Task<BookingDto> ConfirmBookingPaymentAsync(Guid bookingId, Guid userId, ConfirmBookingPaymentDto? dto = null);
    Task<IEnumerable<BookingDto>> GetMyBookingsAsync(Guid userId);
    Task<BookingDto> GetBookingByIdAsync(Guid bookingId, Guid requesterId, bool isAdmin);
    Task<BookingInvoiceDto> GetBookingInvoiceAsync(Guid bookingId, Guid requesterId, bool isAdmin);
    Task<bool> CancelBookingAsync(Guid bookingId, Guid userId);
}
