using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;

namespace SportConnect.Application.Services.Bookings;

public class SlotHoldService : ISlotHoldService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotHoldStore _slotHoldStore;
    private readonly IBookingRealtimePublisher _realtimePublisher;
    private readonly BookingHoldSettings _holdSettings;

    public SlotHoldService(
        IUnitOfWork unitOfWork,
        ISlotHoldStore slotHoldStore,
        IBookingRealtimePublisher realtimePublisher,
        IOptions<BookingHoldSettings> holdOptions)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(slotHoldStore);
        ArgumentNullException.ThrowIfNull(realtimePublisher);
        ArgumentNullException.ThrowIfNull(holdOptions);

        _unitOfWork = unitOfWork;
        _slotHoldStore = slotHoldStore;
        _realtimePublisher = realtimePublisher;
        _holdSettings = holdOptions.Value;
    }

    public async Task<SlotHoldResultDto> HoldSlotsAsync(
        Guid userId,
        CreateSlotHoldDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Slots == null || dto.Slots.Count == 0)
        {
            throw new BadRequestException("Vui lòng chọn ít nhất một khung giờ.", ErrorCodes.BookingInvalidTimeRange);
        }

        var venue = (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => v.Id == dto.VenueId)).FirstOrDefault()
            ?? throw new NotFoundException("Venue not found", ErrorCodes.BookingVenueNotFound);

        if (!string.Equals(venue.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Cơ sở thể thao hiện chưa được kích hoạt hoặc đang tạm ngưng.", ErrorCodes.BookingVenueInactive);
        }

        if (!venue.AllowOnlineBooking)
        {
            throw new BadRequestException(
                "Cơ sở này hiện tắt đặt sân trực tuyến. Vui lòng liên hệ trực tiếp qua Zalo hoặc số điện thoại.",
                ErrorCodes.BookingOnlineDisabled);
        }

        var courtIds = dto.Slots.Select(s => s.CourtId).Distinct().ToList();
        var courts = (await _unitOfWork.ReadRepository<Court>()
            .FindAsync(c => c.VenueId == dto.VenueId && courtIds.Contains(c.Id)))
            .ToDictionary(c => c.Id);

        foreach (var slot in dto.Slots)
        {
            if (!courts.TryGetValue(slot.CourtId, out var court))
            {
                throw new NotFoundException("Court not found", ErrorCodes.BookingCourtNotFound);
            }

            if (!string.Equals(court.Status, "AVAILABLE", StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException("Sân con hiện không khả dụng để đặt lịch.", ErrorCodes.BookingCourtUnavailable);
            }

            if (slot.EndTime <= slot.StartTime)
            {
                throw new BadRequestException("End time must be after start time", ErrorCodes.BookingInvalidTimeRange);
            }

            if (slot.StartTime.Date != slot.EndTime.Date ||
                slot.StartTime.TimeOfDay < venue.OperatingStartHour ||
                slot.EndTime.TimeOfDay > venue.OperatingEndHour)
            {
                throw new BadRequestException("Khung giờ đặt nằm ngoài giờ hoạt động của cơ sở.", ErrorCodes.BookingOutsideOperatingHours);
            }

            if (slot.StartTime < VietnamTime.Now)
            {
                throw new BadRequestException("Cannot book in the past", ErrorCodes.BookingPastTime);
            }
        }

        // Kiểm tra trùng lịch với các Booking đã tồn tại trong DB (chưa bị hủy & chưa hết hạn HOLDING)
        var minStart = dto.Slots.Min(s => s.StartTime);
        var maxEnd = dto.Slots.Max(s => s.EndTime);
        var nowUtc = DateTime.UtcNow;

        var blockRepo = _unitOfWork.ReadRepository<CourtBlock>();
        var overlappingBlocks = blockRepo == null
            ? new List<CourtBlock>()
            : (await blockRepo.FindAsync(cb =>
                cb.VenueId == dto.VenueId &&
                cb.StartTime < maxEnd &&
                cb.EndTime > minStart))
                .ToList();

        foreach (var slot in dto.Slots)
        {
            var isBlocked = overlappingBlocks.Any(cb =>
                (cb.CourtId == null || cb.CourtId == slot.CourtId) &&
                cb.StartTime < slot.EndTime &&
                cb.EndTime > slot.StartTime);

            if (isBlocked)
            {
                throw new BadRequestException(
                    "Khung giờ này hiện đang bị chủ sân khóa.",
                    ErrorCodes.BookingSlotBlocked);
            }
        }

        var existingBookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
            courtIds.Contains(b.CourtId) &&
            b.Status != "CANCELLED" &&
            b.StartTime < maxEnd &&
            b.EndTime > minStart))
            .Where(b => !(string.Equals(b.Status, "HOLDING", StringComparison.OrdinalIgnoreCase) &&
                          b.HoldExpiresAt.HasValue &&
                          b.HoldExpiresAt.Value <= nowUtc))
            .ToList();

        foreach (var slot in dto.Slots)
        {
            var isBooked = existingBookings.Any(b =>
                b.CourtId == slot.CourtId &&
                b.StartTime < slot.EndTime &&
                b.EndTime > slot.StartTime);

            if (isBooked)
            {
                throw new BadRequestException(
                    "Khung giờ bạn chọn vừa được người khác đặt. Vui lòng chọn khung giờ khác.",
                    ErrorCodes.BookingSlotUnavailable);
            }
        }

        var holdSeconds = _holdSettings.HoldDurationSeconds > 0 ? _holdSettings.HoldDurationSeconds : 180;
        var acquireResult = await _slotHoldStore.TryAcquireAsync(
            dto.VenueId,
            userId,
            dto.Slots,
            TimeSpan.FromSeconds(holdSeconds),
            cancellationToken);

        if (!acquireResult.Succeeded)
        {
            throw new BadRequestException(
                "Khung giờ bạn chọn đang có người khác giữ chỗ. Vui lòng chọn khung giờ khác.",
                ErrorCodes.BookingSlotHeldByOther);
        }

        var expiresAt = acquireResult.ExpiresAtUtc ?? DateTime.UtcNow.AddSeconds(holdSeconds);

        var events = dto.Slots.Select(s => new SlotAvailabilityEventDto
        {
            VenueId = dto.VenueId,
            Date = s.StartTime.ToString("yyyy-MM-dd"),
            CourtId = s.CourtId,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            UserId = userId,
            HoldExpiresAt = expiresAt,
            EventType = "HELD"
        }).ToList();

        await _realtimePublisher.PublishSlotEventsAsync(events, cancellationToken);

        return new SlotHoldResultDto
        {
            VenueId = dto.VenueId,
            HoldExpiresAt = expiresAt,
            HoldDurationSeconds = holdSeconds,
            Slots = dto.Slots
        };
    }

    public async Task ReleaseSlotsAsync(
        Guid userId,
        ReleaseSlotHoldDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var released = await _slotHoldStore.ReleaseByUserAsync(
            userId,
            dto.VenueId == Guid.Empty ? null : dto.VenueId,
            dto.Slots,
            cancellationToken);

        if (released.Count == 0)
        {
            return;
        }

        var events = released.Select(h => new SlotAvailabilityEventDto
        {
            VenueId = h.VenueId,
            Date = h.StartTime.ToString("yyyy-MM-dd"),
            CourtId = h.CourtId,
            StartTime = h.StartTime,
            EndTime = h.EndTime,
            UserId = h.UserId,
            HoldExpiresAt = null,
            EventType = "RELEASED"
        }).ToList();

        await _realtimePublisher.PublishSlotEventsAsync(events, cancellationToken);
    }
}
