using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Bookings;

public class BookingService : IBookingService
{
    private static readonly TimeSpan AvailabilitySlotDuration = TimeSpan.FromMinutes(30);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingRuleSelector _pricingRuleSelector;

    public BookingService(IUnitOfWork unitOfWork, IPricingRuleSelector pricingRuleSelector)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(pricingRuleSelector);

        _unitOfWork = unitOfWork;
        _pricingRuleSelector = pricingRuleSelector;
    }

    public async Task<List<CourtAvailabilityDto>> GetAvailabilityAsync(Guid venueId, DateTime date)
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

        // Lọc theo courtIds thay cho navigation property b.Court.VenueId và kiểm tra overlap trong ngày (kể cả booking qua 00:00)
        var dayEnd = targetDate.AddDays(1);
        var courtIds = courts.Select(c => c.Id).Distinct().ToList();
        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
            courtIds.Contains(b.CourtId) &&
            b.Status != "CANCELLED" &&
            b.StartTime < dayEnd &&
            b.EndTime > targetDate))
            .ToList();

        var bookingsByCourtId = bookings
            .GroupBy(b => b.CourtId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<CourtAvailabilityDto>(courts.Count);

        foreach (var court in courts)
        {
            var courtBookings = bookingsByCourtId.TryGetValue(court.Id, out var list)
                ? list
                : new List<Booking>();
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

                var isAvailable = !courtBookings.Any(b =>
                    b.StartTime < slotEndDateTime && b.EndTime > slotStartDateTime);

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
                    IsAvailable = isAvailable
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

        // Booking.StartTime/EndTime lưu giờ địa phương Việt Nam (UTC+7)
        if (dto.StartTime < VietnamTime.Now)
        {
            throw new BadRequestException("Cannot book in the past", ErrorCodes.BookingPastTime);
        }

        var priceRules = (await _unitOfWork.ReadRepository<PriceRule>()
            .FindAsync(p => p.VenueId == court.VenueId))
            .ToList();

        var totalPrice = _pricingRuleSelector.CalculateTotalPrice(dto.StartTime, dto.EndTime, priceRules);

        var booking = new Booking
        {
            BookerId = userId,
            CourtId = dto.CourtId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            TotalPrice = totalPrice,
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _unitOfWork.AcquireAppLockAsync($"booking:court:{dto.CourtId}");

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

        return new BookingDto
        {
            Id = booking.Id,
            VenueId = court.VenueId,
            VenueName = venue.Name,
            VenueAddress = venue.Address,
            CourtId = court.Id,
            CourtName = court.CourtName,
            StartTime = booking.StartTime,
            EndTime = booking.EndTime,
            TotalPrice = booking.TotalPrice,
            Status = booking.Status,
            CreatedAt = booking.CreatedAt,
            OrderNumber = booking.OrderNumber
        };
    }

    public async Task<IEnumerable<BookingDto>> GetMyBookingsAsync(Guid userId)
    {
        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b => b.BookerId == userId))
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        return await BookingDtoMapper.MapToDtosAsync(_unitOfWork, bookings);
    }
}
