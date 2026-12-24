using Microsoft.AspNetCore.SignalR;
using SportConnect.API.Hubs;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.API.Services;

public class SignalRBookingRealtimePublisher : IBookingRealtimePublisher
{
    private readonly IHubContext<BookingHub> _hubContext;

    public SignalRBookingRealtimePublisher(IHubContext<BookingHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task PublishSlotEventsAsync(
        IEnumerable<SlotAvailabilityEventDto> events,
        CancellationToken cancellationToken = default)
    {
        var eventList = events?.ToList();
        if (eventList == null || eventList.Count == 0)
        {
            return;
        }

        var grouped = eventList.GroupBy(e => BookingHub.BuildGroupName(e.VenueId, e.Date));
        foreach (var group in grouped)
        {
            await _hubContext.Clients
                .Group(group.Key)
                .SendAsync("SlotAvailabilityChanged", group.ToList(), cancellationToken);
        }
    }
}
