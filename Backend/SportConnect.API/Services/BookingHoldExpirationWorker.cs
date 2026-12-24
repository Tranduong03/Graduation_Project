using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;

namespace SportConnect.API.Services;

/// <summary>
/// Worker chạy nền mỗi 10s để:
/// 1. Dọn các Soft-Lock (ISlotHoldStore) quá hạn 180s và broadcast mở lại ô giờ realtime.
/// 2. Tự động hủy các đơn Booking trạng thái HOLDING quá hạn 180s chưa thanh toán,
///    hoàn lượt Voucher nếu có, và broadcast mở lại ô giờ realtime.
/// </summary>
public class BookingHoldExpirationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ISlotHoldStore _slotHoldStore;
    private readonly IBookingRealtimePublisher _realtimePublisher;
    private readonly BookingHoldSettings _settings;
    private readonly ILogger<BookingHoldExpirationWorker> _logger;

    public BookingHoldExpirationWorker(
        IServiceScopeFactory scopeFactory,
        ISlotHoldStore slotHoldStore,
        IBookingRealtimePublisher realtimePublisher,
        IOptions<BookingHoldSettings> options,
        ILogger<BookingHoldExpirationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _slotHoldStore = slotHoldStore;
        _realtimePublisher = realtimePublisher;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = _settings.CleanupIntervalSeconds > 0 ? _settings.CleanupIntervalSeconds : 10;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredHoldsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing expired booking holds.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task ProcessExpiredHoldsAsync(CancellationToken cancellationToken = default)
    {
        var eventsToPublish = new List<SlotAvailabilityEventDto>();

        // 1. Dọn Soft-Locks quá hạn trong bộ nhớ
        var expiredSoftHolds = _slotHoldStore.PurgeExpired();
        foreach (var hold in expiredSoftHolds)
        {
            eventsToPublish.Add(new SlotAvailabilityEventDto
            {
                VenueId = hold.VenueId,
                Date = hold.StartTime.ToString("yyyy-MM-dd"),
                CourtId = hold.CourtId,
                StartTime = hold.StartTime,
                EndTime = hold.EndTime,
                UserId = hold.UserId,
                HoldExpiresAt = null,
                EventType = "RELEASED"
            });
        }

        // 2. Tự động hủy các đơn Booking trạng thái HOLDING quá hạn 180s
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var nowUtc = DateTime.UtcNow;

        var expiredBookings = (await unitOfWork.ReadRepository<Booking>().FindAsync(b =>
            b.Status == "HOLDING" &&
            b.HoldExpiresAt.HasValue &&
            b.HoldExpiresAt.Value <= nowUtc))
            .ToList();

        if (expiredBookings.Count > 0)
        {
            var courtIds = expiredBookings.Select(b => b.CourtId).Distinct().ToList();
            var courtsById = (await unitOfWork.ReadRepository<Court>()
                .FindAsync(c => courtIds.Contains(c.Id)))
                .ToDictionary(c => c.Id);

            var voucherIds = expiredBookings
                .Where(b => b.VoucherId.HasValue)
                .Select(b => b.VoucherId!.Value)
                .Distinct()
                .ToList();

            var vouchersById = voucherIds.Count == 0
                ? new Dictionary<Guid, Voucher>()
                : (await unitOfWork.ReadRepository<Voucher>()
                    .FindAsync(v => voucherIds.Contains(v.Id)))
                    .ToDictionary(v => v.Id);

            foreach (var booking in expiredBookings)
            {
                booking.Status = "CANCELLED";
                unitOfWork.WriteRepository<Booking>().Update(booking);

                if (booking.VoucherId.HasValue &&
                    vouchersById.TryGetValue(booking.VoucherId.Value, out var voucher) &&
                    voucher.UsedCount > 0)
                {
                    voucher.UsedCount -= 1;
                    unitOfWork.WriteRepository<Voucher>().Update(voucher);
                }

                if (courtsById.TryGetValue(booking.CourtId, out var court))
                {
                    eventsToPublish.Add(new SlotAvailabilityEventDto
                    {
                        VenueId = court.VenueId,
                        Date = booking.StartTime.ToString("yyyy-MM-dd"),
                        CourtId = booking.CourtId,
                        StartTime = booking.StartTime,
                        EndTime = booking.EndTime,
                        UserId = booking.BookerId,
                        HoldExpiresAt = null,
                        EventType = "CANCELLED"
                    });
                }
            }

            await unitOfWork.CompleteAsync();
            _logger.LogInformation("Auto-cancelled {Count} expired HOLDING booking(s).", expiredBookings.Count);
        }

        if (eventsToPublish.Count > 0)
        {
            await _realtimePublisher.PublishSlotEventsAsync(eventsToPublish, cancellationToken);
        }
    }
}
