using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.External;

public interface IBookingRealtimePublisher
{
    Task PublishSlotEventsAsync(
        IEnumerable<SlotAvailabilityEventDto> events,
        CancellationToken cancellationToken = default);
}
