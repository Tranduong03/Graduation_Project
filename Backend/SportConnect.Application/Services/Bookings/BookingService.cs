using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Core.Utilities;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.Application.Services.Bookings;

public class BookingService : IBookingService
{
    private static readonly TimeSpan AvailabilitySlotDuration = TimeSpan.FromMinutes(30);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingRuleSelector _pricingRuleSelector;
    private readonly ISlotHoldStore? _slotHoldStore;
    private readonly IBookingRealtimePublisher? _realtimePublisher;
    private readonly BookingHoldSettings _holdSettings;
    private readonly INotificationService? _notificationService;
    private readonly IBookingCancellationSyncService? _cancellationSyncService;

    public BookingService(
        IUnitOfWork unitOfWork,
        IPricingRuleSelector pricingRuleSelector,
        ISlotHoldStore? slotHoldStore = null,
        IBookingRealtimePublisher? realtimePublisher = null,
        IOptions<BookingHoldSettings>? holdOptions = null,
        INotificationService? notificationService = null,
        IBookingCancellationSyncService? cancellationSyncService = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(pricingRuleSelector);

        _unitOfWork = unitOfWork;
        _pricingRuleSelector = pricingRuleSelector;
        _slotHoldStore = slotHoldStore;
        _realtimePublisher = realtimePublisher;
        _holdSettings = holdOptions?.Value ?? new BookingHoldSettings();
        _notificationService = notificationService;
        _cancellationSyncService = cancellationSyncService;
    }

    public async Task<List<CourtAvailabilityDto>> GetAvailabilityAsync(
        Guid venueId,
        DateTime date,
        Guid? currentUserId = null)
    {
        var targetDate = date.Date;
        var dayOfWeekIndex = (int)targetDate.DayOfWeek;

        var venue = (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => v.Id == venueId)).FirstOrDefault()
            ?? throw new NotFoundException("Venue not found", ErrorCodes.BookingVenueNotFound);

        var courts = (await _unitOfWork.ReadRepository<Court>()
            .FindAsync(c => c.VenueId == venueId && c.Status == "AVAILABLE"))
            .ToList();

        if (courts.Count == 0)
        {
            return new List<CourtAvailabilityDto>();
        }

        var priceRules = (await _unitOfWork.ReadRepository<PriceRule>()
            .FindAsync(p => p.VenueId == venueId))
            .ToList();

        var dayEnd = targetDate.AddDays(1);
        var courtIds = courts.Select(c => c.Id).Distinct().ToList();
        var nowUtc = DateTime.UtcNow;

        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
            courtIds.Contains(b.CourtId) &&
            b.Status != "CANCELLED" &&
            b.StartTime < dayEnd &&
            b.EndTime > targetDate))
            .Where(b => !IsExpiredHoldingBooking(b, nowUtc))
            .ToList();

        var bookingsByCourtId = bookings
            .GroupBy(b => b.CourtId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var activeSoftHolds = _slotHoldStore?.GetActiveHolds(courtIds, targetDate) ?? Array.Empty<SlotHoldEntry>();
        var holdsByCourtId = activeSoftHolds
            .GroupBy(h => h.CourtId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var blockRepo = _unitOfWork.ReadRepository<CourtBlock>();
        var courtBlocks = blockRepo == null
            ? new List<CourtBlock>()
            : (await blockRepo.FindAsync(cb =>
                cb.VenueId == venueId &&
                cb.StartTime < dayEnd &&
                cb.EndTime > targetDate))
                .ToList();

        var result = new List<CourtAvailabilityDto>(courts.Count);

        foreach (var court in courts)
        {
            var courtBookings = bookingsByCourtId.TryGetValue(court.Id, out var list)
                ? list
                : new List<Booking>();
            var courtHolds = holdsByCourtId.TryGetValue(court.Id, out var hList)
                ? hList
                : new List<SlotHoldEntry>();
            var timeSlots = new List<TimeSlotDto>();

            var currentSlotStart = venue.OperatingStartHour;
            var endOfDay = venue.OperatingEndHour;

            while (currentSlotStart < endOfDay)
            {
                var currentSlotEnd = currentSlotStart.Add(AvailabilitySlotDuration);
                if (currentSlotEnd > endOfDay)
                {
                    currentSlotEnd = endOfDay;
                }

                var slotStartDateTime = targetDate.Add(currentSlotStart);
                var slotEndDateTime = targetDate.Add(currentSlotEnd);

                var overlappingBooking = courtBookings.FirstOrDefault(b =>
                    b.StartTime < slotEndDateTime && b.EndTime > slotStartDateTime);

                string slotStatus;
                bool isAvailable;
                DateTime? holdExpiresAt = null;

                var overlappingBlock = courtBlocks.FirstOrDefault(cb =>
                    (cb.CourtId == null || cb.CourtId == court.Id) &&
                    cb.StartTime < slotEndDateTime &&
                    cb.EndTime > slotStartDateTime);

                if (overlappingBlock != null)
                {
                    slotStatus = "BLOCKED";
                    isAvailable = false;
                }
                else if (overlappingBooking != null)
                {
                    if (string.Equals(overlappingBooking.Status, "HOLDING", StringComparison.OrdinalIgnoreCase))
                    {
                        var isMine = currentUserId.HasValue && overlappingBooking.BookerId == currentUserId.Value;
                        slotStatus = isMine ? "HELD_BY_ME" : "HELD_BY_OTHER";
                        isAvailable = false;
                        holdExpiresAt = overlappingBooking.HoldExpiresAt;
                    }
                    else
                    {
                        slotStatus = "BOOKED";
                        isAvailable = false;
                    }
                }
                else
                {
                    var overlappingHold = courtHolds.FirstOrDefault(h =>
                        h.StartTime < slotEndDateTime && h.EndTime > slotStartDateTime);

                    if (overlappingHold != null)
                    {
                        var isMine = currentUserId.HasValue && overlappingHold.UserId == currentUserId.Value;
                        slotStatus = isMine ? "HELD_BY_ME" : "HELD_BY_OTHER";
                        // Chính user đang giữ soft-hold vẫn có thể chọn/điều chỉnh; người khác không được chọn
                        isAvailable = isMine;
                        holdExpiresAt = overlappingHold.ExpiresAtUtc;
                    }
                    else
                    {
                        slotStatus = "AVAILABLE";
                        isAvailable = true;
                    }
                }

                var slotPrice = _pricingRuleSelector.CalculateBlockPrice(
                    currentSlotStart,
                    currentSlotEnd,
                    priceRules,
                    dayOfWeekIndex);

                timeSlots.Add(new TimeSlotDto
                {
                    StartTime = slotStartDateTime,
                    EndTime = slotEndDateTime,
                    Price = slotPrice,
                    IsAvailable = isAvailable,
                    SlotStatus = slotStatus,
                    HoldExpiresAt = holdExpiresAt
                });

                currentSlotStart = currentSlotEnd;
            }

            result.Add(new CourtAvailabilityDto
            {
                CourtId = court.Id,
                CourtName = court.CourtName,
                SportType = court.SportType,
                TimeSlots = timeSlots
            });
        }

        return result;
    }

    public async Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(dto.CourtId)
            ?? throw new NotFoundException("Court not found", ErrorCodes.BookingCourtNotFound);

        if (!string.Equals(court.Status, "AVAILABLE", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Sân con hiện không khả dụng để đặt lịch.", ErrorCodes.BookingCourtUnavailable);
        }

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId)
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

        var priceRules = (await _unitOfWork.ReadRepository<PriceRule>()
            .FindAsync(p => p.VenueId == court.VenueId))
            .ToList();

        var basePrice = _pricingRuleSelector.CalculateTotalPrice(dto.StartTime, dto.EndTime, priceRules);
        decimal discountAmount = 0m;
        Voucher? appliedVoucher = null;

        if (!string.IsNullOrWhiteSpace(dto.VoucherCode))
        {
            var normalizedCode = dto.VoucherCode.Trim().ToUpperInvariant();
            appliedVoucher = (await _unitOfWork.ReadRepository<Voucher>().FindAsync(v =>
                v.VenueId == court.VenueId &&
                v.Code == normalizedCode))
                .FirstOrDefault();

            if (appliedVoucher == null ||
                !string.Equals(appliedVoucher.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase) ||
                appliedVoucher.ExpiryDate.Date < VietnamTime.Now.Date ||
                appliedVoucher.UsedCount >= appliedVoucher.MaxUse)
            {
                throw new BadRequestException(
                    "Mã giảm giá không hợp lệ, đã hết hạn hoặc đã hết lượt sử dụng.",
                    ErrorCodes.VoucherInvalidOrExpired);
            }

            discountAmount = Math.Round(basePrice * appliedVoucher.DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
            if (discountAmount > basePrice) discountAmount = basePrice;
        }

        var totalPrice = basePrice - discountAmount;
        var holdSeconds = _holdSettings.HoldDurationSeconds > 0 ? _holdSettings.HoldDurationSeconds : 180;
        var createdAtUtc = DateTime.UtcNow;
        var holdExpiresAtUtc = createdAtUtc.AddSeconds(holdSeconds);

        var booking = new Booking
        {
            BookerId = userId,
            CourtId = dto.CourtId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            TotalPrice = totalPrice,
            DiscountAmount = discountAmount,
            VoucherId = appliedVoucher?.Id,
            Status = "HOLDING",
            HoldExpiresAt = holdExpiresAtUtc,
            CreatedAt = createdAtUtc
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _unitOfWork.AcquireAppLockAsync($"booking:court:{dto.CourtId}");

            if (_slotHoldStore != null &&
                _slotHoldStore.IsHeldByAnotherUser(dto.CourtId, dto.StartTime, dto.EndTime, userId))
            {
                throw new BadRequestException(
                    "Khung giờ này đang được người khác giữ chỗ. Vui lòng chọn khung giờ khác.",
                    ErrorCodes.BookingSlotHeldByOther);
            }

            var blockRepo = _unitOfWork.ReadRepository<CourtBlock>();
            var overlappingBlocks = blockRepo == null
                ? Enumerable.Empty<CourtBlock>()
                : await blockRepo.FindAsync(cb =>
                    cb.VenueId == court.VenueId &&
                    (cb.CourtId == null || cb.CourtId == dto.CourtId) &&
                    cb.StartTime < dto.EndTime &&
                    cb.EndTime > dto.StartTime);

            if (overlappingBlocks.Any())
            {
                throw new BadRequestException(
                    "Khung giờ này hiện đang bị chủ sân khóa.",
                    ErrorCodes.BookingSlotBlocked);
            }

            var nowUtc = DateTime.UtcNow;
            var existingBookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
                b.CourtId == dto.CourtId &&
                b.Status != "CANCELLED" &&
                b.StartTime < dto.EndTime &&
                b.EndTime > dto.StartTime))
                .Where(b => !IsExpiredHoldingBooking(b, nowUtc))
                .ToList();

            if (existingBookings.Any())
            {
                throw new BadRequestException("The selected time slot is no longer available.", ErrorCodes.BookingSlotUnavailable);
            }

            if (appliedVoucher != null)
            {
                appliedVoucher.UsedCount += 1;
                _unitOfWork.WriteRepository<Voucher>().Update(appliedVoucher);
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

        // Giải phóng soft-hold (vì đã chuyển sang DB HOLDING) và phát tín hiệu realtime
        if (_slotHoldStore != null)
        {
            await _slotHoldStore.ReleaseCourtOverlapForUserAsync(userId, dto.CourtId, dto.StartTime, dto.EndTime);
        }

        if (_realtimePublisher != null)
        {
            await _realtimePublisher.PublishSlotEventsAsync(new[]
            {
                new SlotAvailabilityEventDto
                {
                    VenueId = court.VenueId,
                    Date = booking.StartTime.ToString("yyyy-MM-dd"),
                    CourtId = booking.CourtId,
                    StartTime = booking.StartTime,
                    EndTime = booking.EndTime,
                    UserId = userId,
                    HoldExpiresAt = booking.HoldExpiresAt,
                    EventType = "HELD"
                }
            });
        }

        return new BookingDto
        {
            Id = booking.Id,
            VenueId = court.VenueId,
            VenueName = venue.Name,
            VenueAddress = venue.Address,
            VenueBankQrUrl = venue.BankQrUrl,
            VenueBankName = venue.BankName,
            VenueBankAccountNumber = venue.BankAccountNumber,
            VenueBankAccountName = venue.BankAccountName,
            CourtId = court.Id,
            CourtName = court.CourtName,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            TotalPrice = booking.TotalPrice,
            DiscountAmount = booking.DiscountAmount,
            Status = booking.Status,
            HoldExpiresAt = booking.HoldExpiresAt,
            CreatedAt = booking.CreatedAt,
            OrderNumber = booking.OrderNumber
        };
    }

    public async Task<BookingDto> ConfirmBookingPaymentAsync(
        Guid bookingId,
        Guid userId,
        ConfirmBookingPaymentDto? dto = null)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId)
            ?? throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.BookingNotFound);

        if (booking.BookerId != userId)
        {
            throw new ForbiddenException("Bạn không có quyền thanh toán đơn đặt sân này.", ErrorCodes.BookingForbidden);
        }

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
        var venue = court != null ? await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId) : null;

        // Idempotent nếu đơn đã được xác nhận thanh toán trước đó
        if (string.Equals(booking.Status, "PENDING", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(booking.Status, "CONFIRMED", StringComparison.OrdinalIgnoreCase))
        {
            var existingMapped = await BookingDtoMapper.MapToDtosAsync(
                _unitOfWork,
                new List<Booking> { booking },
                includeBookerDetails: true,
                preloadedCourts: court != null ? new Dictionary<Guid, Court> { [court.Id] = court } : null,
                preloadedVenues: venue != null ? new Dictionary<Guid, Venue> { [venue.Id] = venue } : null);
            return existingMapped.First();
        }

        if (!string.Equals(booking.Status, "HOLDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "Đơn đặt sân đã bị hủy hoặc không ở trạng thái chờ thanh toán.",
                ErrorCodes.BookingInvalidStatus);
        }

        if (booking.HoldExpiresAt.HasValue && booking.HoldExpiresAt.Value <= DateTime.UtcNow)
        {
            booking.Status = "CANCELLED";
            _unitOfWork.WriteRepository<Booking>().Update(booking);
            await RefundVoucherUsageIfAnyAsync(booking);
            await _unitOfWork.CompleteAsync();

            if (_realtimePublisher != null && court != null)
            {
                await _realtimePublisher.PublishSlotEventsAsync(new[]
                {
                    new SlotAvailabilityEventDto
                    {
                        VenueId = court.VenueId,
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

            throw new BadRequestException(
                "Đơn đã quá giờ thanh toán. Vui lòng tạo đơn mới.",
                ErrorCodes.BookingHoldExpired);
        }

        if (string.IsNullOrWhiteSpace(dto?.ReceiptUrl))
        {
            throw new BadRequestException(
                "Vui lòng tải lên hình ảnh hóa đơn chuyển khoản để xác nhận giữ sân.",
                ErrorCodes.BookingReceiptRequired);
        }

        if (!UrlValidator.IsSafeHttpUrl(dto.ReceiptUrl))
        {
            throw new BadRequestException(
                "Đường dẫn ảnh hóa đơn chuyển khoản không hợp lệ (chỉ chấp nhận URL http/https).",
                ErrorCodes.BookingReceiptUrlInvalid);
        }

        booking.Status = "PENDING";
        booking.HoldExpiresAt = null;
        booking.ReceiptUrl = dto.ReceiptUrl.Trim();

        _unitOfWork.WriteRepository<Booking>().Update(booking);
        await _unitOfWork.CompleteAsync();

        if (_notificationService != null && venue != null)
        {
            try
            {
                await _notificationService.CreateNotificationAsync(
                    venue.OwnerId,
                    "Có đơn đặt sân mới chờ duyệt bill 🧾",
                    $"Đơn #{booking.OrderNumber} tại {venue.Name} ({court?.CourtName ?? "Sân"}) ngày {booking.StartTime:dd/MM/yyyy} ({booking.StartTime:HH:mm}-{booking.EndTime:HH:mm}) đã tải lên bill chuyển khoản.");
            }
            catch
            {
                // Không làm gián đoạn luồng xác nhận thanh toán nếu lỗi gửi thông báo
            }
        }

        if (_realtimePublisher != null && court != null)
        {
            await _realtimePublisher.PublishSlotEventsAsync(new[]
            {
                new SlotAvailabilityEventDto
                {
                    VenueId = court.VenueId,
                    Date = booking.StartTime.ToString("yyyy-MM-dd"),
                    CourtId = booking.CourtId,
                    StartTime = booking.StartTime,
                    EndTime = booking.EndTime,
                    UserId = booking.BookerId,
                    HoldExpiresAt = null,
                    EventType = "BOOKED"
                }
            });
        }

        var mapped = await BookingDtoMapper.MapToDtosAsync(
            _unitOfWork,
            new List<Booking> { booking },
            includeBookerDetails: true,
            preloadedCourts: court != null ? new Dictionary<Guid, Court> { [court.Id] = court } : null,
            preloadedVenues: venue != null ? new Dictionary<Guid, Venue> { [venue.Id] = venue } : null);

        return mapped.First();
    }

    public async Task<IEnumerable<BookingDto>> GetMyBookingsAsync(Guid userId)
    {
        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b => b.BookerId == userId))
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        return await BookingDtoMapper.MapToDtosAsync(_unitOfWork, bookings);
    }

    public async Task<BookingDto> GetBookingByIdAsync(Guid bookingId, Guid requesterId, bool isAdmin)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId)
            ?? throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.BookingNotFound);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
        var venue = court != null ? await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId) : null;
        var isOwner = venue != null && venue.OwnerId == requesterId;

        if (!isAdmin && booking.BookerId != requesterId && !isOwner)
        {
            throw new ForbiddenException("Bạn không có quyền xem đơn đặt sân này.", ErrorCodes.BookingForbidden);
        }

        var mapped = await BookingDtoMapper.MapToDtosAsync(
            _unitOfWork,
            new List<Booking> { booking },
            includeBookerDetails: true,
            preloadedCourts: court != null ? new Dictionary<Guid, Court> { [court.Id] = court } : null,
            preloadedVenues: venue != null ? new Dictionary<Guid, Venue> { [venue.Id] = venue } : null);

        return mapped.First();
    }

    public async Task<BookingInvoiceDto> GetBookingInvoiceAsync(Guid bookingId, Guid requesterId, bool isAdmin)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId)
            ?? throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.BookingNotFound);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId)
            ?? throw new NotFoundException("Court not found", ErrorCodes.BookingCourtNotFound);

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId)
            ?? throw new NotFoundException("Venue not found", ErrorCodes.BookingVenueNotFound);

        var isOwner = venue.OwnerId == requesterId;
        var isBooker = booking.BookerId.HasValue && booking.BookerId.Value == requesterId;
        if (!isAdmin && !isBooker && !isOwner)
        {
            throw new ForbiddenException("Bạn không có quyền xem hóa đơn đặt sân này.", ErrorCodes.BookingForbidden);
        }

        User? booker = booking.BookerId.HasValue
            ? await _unitOfWork.Repository<User>().GetByIdAsync(booking.BookerId.Value)
            : null;

        var posOrders = (await _unitOfWork.ReadRepository<PosOrder>()
            .FindAsync(o => o.BookingId == booking.Id && o.Status != "CANCELLED"))
            .ToList();

        var posOrderIds = posOrders.Select(o => o.Id).ToList();
        var posItemsRaw = posOrderIds.Count == 0
            ? new List<PosOrderItem>()
            : (await _unitOfWork.ReadRepository<PosOrderItem>()
                .FindAsync(i => posOrderIds.Contains(i.PosOrderId)))
                .ToList();

        var statusByOrderId = posOrders.ToDictionary(o => o.Id, o => o.Status);
        var posItems = posItemsRaw.Select(i => new InvoicePosItemDto
        {
            PosOrderId = i.PosOrderId,
            ProductName = i.ProductNameSnapshot,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            OrderStatus = statusByOrderId.GetValueOrDefault(i.PosOrderId, "PAID")
        }).ToList();

        var posAmount = posItems.Sum(i => i.LineTotal);
        var basePrice = booking.TotalPrice + booking.DiscountAmount;

        var matchRepo = _unitOfWork.ReadRepository<MatchEntity>();
        var linkedMatch = matchRepo == null
            ? null
            : (await matchRepo.FindAsync(m => m.BookingId == booking.Id && m.Status != MatchStatuses.Cancelled))
                .FirstOrDefault();

        var resolvedSportType = !string.IsNullOrWhiteSpace(court.SportType)
            ? court.SportType
            : venue.SportTypes?.FirstOrDefault() ?? string.Empty;

        return new BookingInvoiceDto
        {
            BookingId = booking.Id,
            OrderNumber = booking.OrderNumber,
            VenueId = venue.Id,
            VenueName = venue.Name,
            VenueAddress = venue.Address,
            VenuePhone = venue.ContactPhone,
            VenueBankName = venue.BankName,
            VenueBankAccountNumber = venue.BankAccountNumber,
            VenueBankAccountName = venue.BankAccountName,
            VenueBankQrUrl = venue.BankQrUrl,
            CourtId = court.Id,
            CourtName = court.CourtName,
            SportType = resolvedSportType,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            CustomerName = booking.CustomerName ?? booker?.FullName ?? booker?.Username ?? "Khách vãng lai",
            CustomerPhone = booking.CustomerPhone ?? booker?.Phone ?? string.Empty,
            CustomerAvatarUrl = booker?.AvatarUrl,
            Note = booking.Note,
            Status = booking.Status,
            CancelReason = booking.CancelReason,
            ReceiptUrl = booking.ReceiptUrl,
            MonthlyContractId = booking.MonthlyContractId,
            CreatedByOwner = booking.CreatedByOwnerId.HasValue,
            HasMatch = linkedMatch != null,
            MatchId = linkedMatch?.Id,
            BasePrice = basePrice,
            DiscountAmount = booking.DiscountAmount,
            CourtAmount = booking.TotalPrice,
            PosItems = posItems,
            PosAmount = posAmount,
            GrandTotal = booking.TotalPrice + posAmount,
            CreatedAt = booking.CreatedAt
        };
    }

    public async Task<bool> CancelBookingAsync(Guid bookingId, Guid userId)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId)
            ?? throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.BookingNotFound);

        if (booking.BookerId != userId)
        {
            throw new ForbiddenException("Bạn không có quyền hủy đơn đặt sân này.", ErrorCodes.BookingForbidden);
        }

        var canSelfCancel = string.Equals(booking.Status, "HOLDING", StringComparison.OrdinalIgnoreCase)
            && !booking.CreatedByOwnerId.HasValue
            && !booking.MonthlyContractId.HasValue;

        if (!canSelfCancel)
        {
            throw new BadRequestException(
                "Bạn vui lòng liên hệ chủ sân để hủy lịch đặt nhé.",
                ErrorCodes.BookingContactOwnerToCancel);
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            booking.Status = "CANCELLED";
            booking.HoldExpiresAt = null;
            booking.CancelledByUserId = userId;
            booking.CancelledAt = DateTime.UtcNow;
            _unitOfWork.WriteRepository<Booking>().Update(booking);
            await RefundVoucherUsageIfAnyAsync(booking);
            await _unitOfWork.CompleteAsync();

            if (_cancellationSyncService != null)
            {
                await _cancellationSyncService.DetachMatchesForCancelledBookingsAsync(
                    new[] { booking.Id },
                    "Người đặt đã hủy đơn giữ chỗ.");
            }

            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        if (_realtimePublisher != null)
        {
            var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
            if (court != null)
            {
                await _realtimePublisher.PublishSlotEventsAsync(new[]
                {
                    new SlotAvailabilityEventDto
                    {
                        VenueId = court.VenueId,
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
        }

        return true;
    }

    private static bool IsExpiredHoldingBooking(Booking booking, DateTime nowUtc)
        => string.Equals(booking.Status, "HOLDING", StringComparison.OrdinalIgnoreCase) &&
           booking.HoldExpiresAt.HasValue &&
           booking.HoldExpiresAt.Value <= nowUtc;

    private async Task RefundVoucherUsageIfAnyAsync(Booking booking)
    {
        if (!booking.VoucherId.HasValue)
        {
            return;
        }

        var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(booking.VoucherId.Value);
        if (voucher != null && voucher.UsedCount > 0)
        {
            voucher.UsedCount -= 1;
            _unitOfWork.WriteRepository<Voucher>().Update(voucher);
        }
    }
}
