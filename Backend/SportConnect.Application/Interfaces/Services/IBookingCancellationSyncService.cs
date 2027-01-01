namespace SportConnect.Application.Interfaces.Services;

public interface IBookingCancellationSyncService
{
    Task<int> DetachMatchesForCancelledBookingsAsync(IReadOnlyCollection<Guid> bookingIds, string? cancelReason);
}
