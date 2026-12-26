using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Application.Services.Bookings;

/// <summary>
/// Gom chung batch-load Court/Venue/Match/Booker khi ánh xạ Booking sang BookingDto.
/// </summary>
public static class BookingDtoMapper
{
    public static async Task<List<BookingDto>> MapToDtosAsync(
        IUnitOfWork unitOfWork,
        IReadOnlyCollection<Booking> bookings,
        bool includeBookerDetails = false,
        IReadOnlyDictionary<Guid, Court>? preloadedCourts = null,
        IReadOnlyDictionary<Guid, Venue>? preloadedVenues = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(bookings);

        if (bookings.Count == 0)
        {
            return new List<BookingDto>();
        }

        IReadOnlyDictionary<Guid, Court> courtsById;
        if (preloadedCourts != null)
        {
            courtsById = preloadedCourts;
        }
        else
        {
            var courtIds = bookings.Select(b => b.CourtId).Distinct().ToList();
            courtsById = courtIds.Count == 0
                ? new Dictionary<Guid, Court>()
                : (await unitOfWork.ReadRepository<Court>().FindAsync(c => courtIds.Contains(c.Id)))
                    .ToDictionary(c => c.Id);
        }

        IReadOnlyDictionary<Guid, Venue> venuesById;
        if (preloadedVenues != null)
        {
            venuesById = preloadedVenues;
        }
        else
        {
            var venueIds = courtsById.Values.Select(c => c.VenueId).Distinct().ToList();
            venuesById = venueIds.Count == 0
                ? new Dictionary<Guid, Venue>()
                : (await unitOfWork.ReadRepository<Venue>().FindAsync(v => venueIds.Contains(v.Id)))
                    .ToDictionary(v => v.Id);
        }

        var bookingIds = bookings.Select(b => b.Id).Distinct().ToList();
        var matchBookingIds = bookingIds.Count == 0
            ? new HashSet<Guid>()
            : (await unitOfWork.ReadRepository<Match>()
                    .FindAsync(m => m.BookingId.HasValue && bookingIds.Contains(m.BookingId.Value)))
                .Select(m => m.BookingId!.Value)
                .ToHashSet();

        Dictionary<Guid, User>? bookersById = null;
        if (includeBookerDetails)
        {
            var bookerIds = bookings
                .Where(b => b.BookerId.HasValue)
                .Select(b => b.BookerId!.Value)
                .Distinct()
                .ToList();
            bookersById = bookerIds.Count == 0
                ? new Dictionary<Guid, User>()
                : (await unitOfWork.ReadRepository<User>().FindAsync(u => bookerIds.Contains(u.Id)))
                    .ToDictionary(u => u.Id);
        }

        return bookings.Select(b =>
        {
            courtsById.TryGetValue(b.CourtId, out var court);
            Venue? venue = null;
            if (court != null)
            {
                venuesById.TryGetValue(court.VenueId, out venue);
            }

            User? booker = null;
            if (bookersById != null && b.BookerId.HasValue)
            {
                bookersById.TryGetValue(b.BookerId.Value, out booker);
            }

            return new BookingDto
            {
                Id = b.Id,
                VenueId = venue?.Id ?? Guid.Empty,
                VenueName = venue?.Name ?? "N/A",
                VenueAddress = venue?.Address ?? "N/A",
                CourtId = court?.Id ?? Guid.Empty,
                CourtName = court?.CourtName ?? "N/A",
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                TotalPrice = b.TotalPrice,
                DiscountAmount = b.DiscountAmount,
                ReceiptUrl = b.ReceiptUrl,
                Status = b.Status,
                HoldExpiresAt = b.HoldExpiresAt,
                CreatedAt = b.CreatedAt,
                VenueBankQrUrl = venue?.BankQrUrl,
                VenueBankName = venue?.BankName,
                VenueBankAccountNumber = venue?.BankAccountNumber,
                VenueBankAccountName = venue?.BankAccountName,
                BookerName = includeBookerDetails
                    ? (b.CustomerName ?? booker?.FullName ?? booker?.Username ?? "Unknown")
                    : string.Empty,
                BookerPhone = includeBookerDetails
                    ? (b.CustomerPhone ?? booker?.Phone ?? string.Empty)
                    : string.Empty,
                CustomerName = b.CustomerName,
                CustomerPhone = b.CustomerPhone,
                Note = b.Note,
                CancelReason = b.CancelReason,
                CreatedByOwnerId = b.CreatedByOwnerId,
                MonthlyContractId = b.MonthlyContractId,
                OrderNumber = b.OrderNumber,
                HasMatch = matchBookingIds.Contains(b.Id)
            };
        }).ToList();
    }
}
