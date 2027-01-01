using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Core.Utilities;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.Application.Services.Owner;

public class OwnerBookingService : IOwnerBookingService
{
    private static readonly HashSet<string> AllowedBookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "HOLDING",
        "PENDING",
        "CONFIRMED",
        "CANCELLED",
        "COMPLETED"
    };

    private static readonly HashSet<string> AllowedOwnerCreateStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "HOLDING",
        "PENDING",
        "CONFIRMED"
    };

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingRuleSelector _pricingRuleSelector;
    private readonly IBookingRealtimePublisher? _realtimePublisher;
    private readonly INotificationService? _notificationService;
    private readonly IPhoneBookingLinker? _phoneBookingLinker;
    private readonly IBookingCancellationSyncService? _cancellationSyncService;

    public OwnerBookingService(
        IUnitOfWork unitOfWork,
        IPricingRuleSelector pricingRuleSelector,
        IBookingRealtimePublisher? realtimePublisher = null,
        INotificationService? notificationService = null,
        IPhoneBookingLinker? phoneBookingLinker = null,
        IBookingCancellationSyncService? cancellationSyncService = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(pricingRuleSelector);
        _unitOfWork = unitOfWork;
        _pricingRuleSelector = pricingRuleSelector;
        _realtimePublisher = realtimePublisher;
        _notificationService = notificationService;
        _phoneBookingLinker = phoneBookingLinker;
        _cancellationSyncService = cancellationSyncService;
    }

    public async Task<IEnumerable<BookingDto>> GetOwnerBookingsAsync(Guid ownerId)
    {
        var (venues, courts) = await LoadOwnerVenuesAndCourtsAsync(ownerId);
        if (venues.Count == 0 || courts.Count == 0)
        {
            return new List<BookingDto>();
        }

        var courtIds = courts.Select(c => c.Id).Distinct().ToList();
        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b => courtIds.Contains(b.CourtId)))
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        if (bookings.Count == 0)
        {
            return new List<BookingDto>();
        }

        return await BookingDtoMapper.MapToDtosAsync(
            _unitOfWork,
            bookings,
            includeBookerDetails: true,
            preloadedCourts: courts.ToDictionary(c => c.Id),
            preloadedVenues: venues.ToDictionary(v => v.Id));
    }

    public async Task<BookingDto> CreateOwnerBookingAsync(Guid ownerId, CreateOwnerBookingDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var normalizedStatus = string.IsNullOrWhiteSpace(dto.Status)
            ? "CONFIRMED"
            : dto.Status.Trim().ToUpperInvariant();

        if (!AllowedOwnerCreateStatuses.Contains(normalizedStatus))
        {
            throw new BadRequestException("Trạng thái khởi tạo đơn đặt sân không hợp lệ.", ErrorCodes.BookingInvalidStatus);
        }

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(dto.CourtId)
            ?? throw new NotFoundException("Court not found", ErrorCodes.BookingCourtNotFound);

        if (!string.Equals(court.Status, "AVAILABLE", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Sân con hiện không khả dụng để đặt lịch.", ErrorCodes.BookingCourtUnavailable);
        }

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId)
            ?? throw new NotFoundException("Venue not found", ErrorCodes.BookingVenueNotFound);

        if (venue.OwnerId != ownerId)
        {
            throw new ForbiddenException("Bạn không có quyền tạo đơn cho cơ sở này.", ErrorCodes.OwnerVenueUnauthorized);
        }

        if (string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Cơ sở đang bị quản trị viên đình chỉ hoạt động.", ErrorCodes.OwnerVenueSuspended);
        }

        if (!string.Equals(venue.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Cơ sở thể thao hiện chưa được kích hoạt hoặc đang tạm ngưng.", ErrorCodes.BookingVenueInactive);
        }

        if (dto.EndTime <= dto.StartTime)
        {
            throw new BadRequestException("End time must be after start time", ErrorCodes.BookingInvalidTimeRange);
        }

        if (dto.StartTime.Date != dto.EndTime.Date ||
            dto.StartTime.TimeOfDay < venue.OperatingStartHour ||
            dto.EndTime.TimeOfDay > venue.OperatingEndHour)
        {
            throw new BadRequestException("Khung giờ đặt nằm ngoài giờ hoạt động của cơ sở.", ErrorCodes.BookingOutsideOperatingHours);
        }

        if (dto.StartTime < VietnamTime.Now)
        {
            throw new BadRequestException("Cannot book in the past", ErrorCodes.BookingPastTime);
        }

        var normalizedPhone = PhoneNormalizer.Normalize(dto.CustomerPhone);
        var customerName = string.IsNullOrWhiteSpace(dto.CustomerName) ? null : dto.CustomerName.Trim();

        Guid? bookerId;
        if (dto.BookerId.HasValue && dto.BookerId.Value != Guid.Empty)
        {
            var customer = await _unitOfWork.Repository<User>().GetByIdAsync(dto.BookerId.Value)
                ?? throw new NotFoundException("Không tìm thấy tài khoản khách hàng.", ErrorCodes.AuthUserNotFound);
            bookerId = customer.Id;
        }
        else if (!string.IsNullOrEmpty(normalizedPhone))
        {
            bookerId = _phoneBookingLinker != null
                ? await _phoneBookingLinker.FindUserIdByPhoneAsync(normalizedPhone)
                : (await _unitOfWork.ReadRepository<User>().FindAsync(u => u.Phone == normalizedPhone))
                    .Select(u => (Guid?)u.Id)
                    .FirstOrDefault();
        }
        else
        {
            bookerId = null;
        }

        var priceRules = (await _unitOfWork.ReadRepository<PriceRule>()
            .FindAsync(p => p.VenueId == court.VenueId))
            .ToList();

        var totalPrice = _pricingRuleSelector.CalculateTotalPrice(dto.StartTime, dto.EndTime, priceRules);

        var booking = new Booking
        {
            BookerId = bookerId,
            CreatedByOwnerId = ownerId,
            CourtId = dto.CourtId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            TotalPrice = totalPrice,
            CustomerName = customerName,
            CustomerPhone = normalizedPhone,
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
            Status = normalizedStatus,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _unitOfWork.AcquireAppLockAsync($"booking:court:{dto.CourtId}");

            var blockRepo = _unitOfWork.ReadRepository<CourtBlock>();
            var overlappingBlocks = blockRepo == null
                ? Enumerable.Empty<CourtBlock>()
                : await blockRepo.FindAsync(cb =>
                    cb.VenueId == venue.Id &&
                    (cb.CourtId == null || cb.CourtId == dto.CourtId) &&
                    cb.StartTime < dto.EndTime &&
                    cb.EndTime > dto.StartTime);

            if (overlappingBlocks.Any())
            {
                throw new BadRequestException("Khung giờ này hiện đang bị khóa. Vui lòng mở khóa trước khi tạo đơn.", ErrorCodes.BookingSlotBlocked);
            }

            var existingBookings = await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
                b.CourtId == dto.CourtId &&
                b.Status != "CANCELLED" &&
                b.StartTime < dto.EndTime &&
                b.EndTime > dto.StartTime);

            if (existingBookings.Any())
            {
                throw new BadRequestException("The selected time slot is no longer available.", ErrorCodes.BookingSlotUnavailable);
            }

            await _unitOfWork.WriteRepository<Booking>().AddAsync(booking);
            await _unitOfWork.CompleteAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        if (_realtimePublisher != null)
        {
            await _realtimePublisher.PublishSlotEventsAsync(new[]
            {
                new SlotAvailabilityEventDto
                {
                    VenueId = venue.Id,
                    Date = booking.StartTime.ToString("yyyy-MM-dd"),
                    CourtId = booking.CourtId,
                    StartTime = booking.StartTime,
                    EndTime = booking.EndTime,
                    UserId = booking.BookerId,
                    HoldExpiresAt = booking.HoldExpiresAt,
                    EventType = "BOOKED"
                }
            });
        }

        var mapped = await BookingDtoMapper.MapToDtosAsync(
            _unitOfWork,
            new List<Booking> { booking },
            includeBookerDetails: true,
            preloadedCourts: new Dictionary<Guid, Court> { [court.Id] = court },
            preloadedVenues: new Dictionary<Guid, Venue> { [venue.Id] = venue });

        return mapped.First();
    }

    public async Task<bool> UpdateBookingStatusAsync(Guid bookingId, Guid ownerId, string status, string? cancelReason = null)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return false;
        }

        var normalizedStatus = status.Trim().ToUpperInvariant();
        if (!AllowedBookingStatuses.Contains(normalizedStatus))
        {
            return false;
        }

        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId);
        if (booking == null)
        {
            return false;
        }

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
        if (court == null)
        {
            return false;
        }

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId);
        if (venue == null || venue.OwnerId != ownerId)
        {
            return false;
        }

        var currentStatus = (booking.Status ?? string.Empty).Trim().ToUpperInvariant();
        if (currentStatus == "CANCELLED" || currentStatus == "COMPLETED")
        {
            throw new BadRequestException(
                "Không thể thay đổi trạng thái đơn đặt sân đã hủy hoặc đã hoàn tất.",
                ErrorCodes.BookingInvalidStatus);
        }

        if (normalizedStatus == "CONFIRMED" &&
            string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "Cơ sở đang bị quản trị viên đình chỉ hoạt động.",
                ErrorCodes.OwnerVenueSuspended);
        }

        if (normalizedStatus == "CANCELLED")
        {
            if (string.IsNullOrWhiteSpace(cancelReason))
            {
                throw new BadRequestException(
                    "Vui lòng nhập lý do hủy đơn đặt sân.",
                    ErrorCodes.BookingCancelReasonRequired);
            }

            booking.CancelReason = cancelReason.Trim();
            booking.CancelledByUserId = ownerId;
            booking.CancelledAt = DateTime.UtcNow;
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            if (normalizedStatus == "CANCELLED" && booking.VoucherId.HasValue)
            {
                var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(booking.VoucherId.Value);
                if (voucher != null && voucher.UsedCount > 0)
                {
                    voucher.UsedCount -= 1;
                    _unitOfWork.WriteRepository<Voucher>().Update(voucher);
                }
            }

            booking.Status = normalizedStatus;
            if (normalizedStatus != "HOLDING")
            {
                booking.HoldExpiresAt = null;
            }
            _unitOfWork.WriteRepository<Booking>().Update(booking);
            await _unitOfWork.CompleteAsync();

            if (normalizedStatus == "CANCELLED" && _cancellationSyncService != null)
            {
                await _cancellationSyncService.DetachMatchesForCancelledBookingsAsync(
                    new[] { booking.Id },
                    booking.CancelReason);
            }

            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        if (_realtimePublisher != null && normalizedStatus == "CANCELLED")
        {
            await _realtimePublisher.PublishSlotEventsAsync(new[]
            {
                new SlotAvailabilityEventDto
                {
                    VenueId = venue.Id,
                    Date = booking.StartTime.ToString("yyyy-MM-dd"),
                    CourtId = booking.CourtId,
                    StartTime = booking.StartTime,
                    EndTime = booking.EndTime,
                    UserId = booking.BookerId,
                    HoldExpiresAt = null,
                    EventType = "CANCELLED"
                }
            });
        }

        if (_notificationService != null && booking.BookerId.HasValue && booking.BookerId.Value != ownerId)
        {
            try
            {
                if (normalizedStatus == "CONFIRMED")
                {
                    await _notificationService.CreateNotificationAsync(
                        booking.BookerId.Value,
                        "Đơn đặt sân đã được xác nhận ✅",
                        $"Chủ sân {venue.Name} đã xác nhận đơn #{booking.OrderNumber} ({court.CourtName}, {booking.StartTime:dd/MM/yyyy HH:mm}-{booking.EndTime:HH:mm}).");
                }
                else if (normalizedStatus == "CANCELLED")
                {
                    await _notificationService.CreateNotificationAsync(
                        booking.BookerId.Value,
                        "Đơn đặt sân đã bị hủy ❌",
                        $"Chủ sân {venue.Name} đã hủy đơn #{booking.OrderNumber} ({court.CourtName}, {booking.StartTime:dd/MM/yyyy HH:mm}). Lý do: {booking.CancelReason}");
                }
            }
            catch
            {
                // Không làm gián đoạn luồng cập nhật trạng thái đơn
            }
        }

        return true;
    }

    public async Task<OwnerDashboardStatsDto> GetOwnerDashboardStatsAsync(Guid ownerId)
    {
        var (venues, courts) = await LoadOwnerVenuesAndCourtsAsync(ownerId);
        if (venues.Count == 0)
        {
            return new OwnerDashboardStatsDto();
        }

        var venueIds = venues.Select(v => v.Id).Distinct().ToList();
        var courtIds = courts.Select(c => c.Id).Distinct().ToList();

        var now = VietnamTime.Now;
        var startOfDay = now.Date;
        var endOfDay = startOfDay.AddDays(1).AddTicks(-1);
        var startOfWeek = GetStartOfWeekMonday(now);
        var endOfWeek = startOfWeek.AddDays(7).AddTicks(-1);

        var minBookingQueryTime = startOfWeek < startOfDay ? startOfWeek : startOfDay;
        var allBookings = courtIds.Count == 0
            ? new List<Booking>()
            : (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
                courtIds.Contains(b.CourtId) &&
                b.Status != "CANCELLED" &&
                b.StartTime >= minBookingQueryTime &&
                b.StartTime <= endOfWeek))
                .ToList();

        var todayBookingsCount = allBookings.Count(b => b.StartTime >= startOfDay && b.StartTime <= endOfDay);
        var weeklyRevenue = allBookings
            .Where(b => b.StartTime >= startOfWeek && b.StartTime <= endOfWeek &&
                        (b.Status == "CONFIRMED" || b.Status == "COMPLETED"))
            .Sum(b => b.TotalPrice);

        var allReviews = (await _unitOfWork.ReadRepository<Review>().FindAsync(r =>
            venueIds.Contains(r.VenueId) &&
            r.CreatedAt >= startOfWeek &&
            r.CreatedAt <= endOfWeek))
            .ToList();

        return new OwnerDashboardStatsDto
        {
            TodayBookings = todayBookingsCount,
            WeeklyRevenue = weeklyRevenue,
            NewReviews = allReviews.Count
        };
    }

    private async Task<(List<Venue> Venues, List<Court> Courts)> LoadOwnerVenuesAndCourtsAsync(Guid ownerId)
    {
        var venues = (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => v.OwnerId == ownerId)).ToList();
        if (venues.Count == 0)
        {
            return (venues, new List<Court>());
        }

        var venueIds = venues.Select(v => v.Id).Distinct().ToList();
        var courts = (await _unitOfWork.ReadRepository<Court>().FindAsync(c => venueIds.Contains(c.VenueId))).ToList();
        return (venues, courts);
    }

    /// <summary>
    /// Tính thứ Hai đầu tuần (00:00:00) cho bất kỳ ngày nào trong tuần, kể cả Chủ Nhật (DayOfWeek == 0).
    /// </summary>
    public static DateTime GetStartOfWeekMonday(DateTime dateTime)
    {
        var diffFromMonday = ((int)dateTime.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return dateTime.Date.AddDays(-diffFromMonday);
    }
}
