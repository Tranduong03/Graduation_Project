using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Entities;
using SportConnect.Core.Utilities;

namespace SportConnect.Application.Services.Bookings;

public class PhoneBookingLinker : IPhoneBookingLinker
{
    private readonly IUnitOfWork _unitOfWork;

    public PhoneBookingLinker(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid?> FindUserIdByPhoneAsync(string? rawPhone)
    {
        var normalized = PhoneNormalizer.Normalize(rawPhone);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        var directMatch = (await _unitOfWork.ReadRepository<User>()
            .FindAsync(u => u.Phone == normalized))
            .FirstOrDefault();
        if (directMatch != null)
        {
            return directMatch.Id;
        }

        var candidates = await _unitOfWork.ReadRepository<User>()
            .FindAsync(u => u.Phone != null && u.Phone != string.Empty);

        var matched = candidates.FirstOrDefault(u =>
            string.Equals(PhoneNormalizer.Normalize(u.Phone), normalized, StringComparison.Ordinal));

        return matched?.Id;
    }

    public async Task<int> LinkUnclaimedRecordsForUserAsync(Guid userId, string? rawPhone)
    {
        var normalized = PhoneNormalizer.Normalize(rawPhone);
        if (string.IsNullOrEmpty(normalized))
        {
            return 0;
        }

        var linkedCount = 0;

        var unclaimedBookings = (await _unitOfWork.ReadRepository<Booking>()
            .FindAsync(b => b.BookerId == null && b.CustomerPhone != null && b.CustomerPhone != string.Empty))
            .Where(b => string.Equals(PhoneNormalizer.Normalize(b.CustomerPhone), normalized, StringComparison.Ordinal))
            .ToList();

        foreach (var booking in unclaimedBookings)
        {
            booking.BookerId = userId;
            booking.CustomerPhone = normalized;
            _unitOfWork.WriteRepository<Booking>().Update(booking);
            linkedCount++;
        }

        var unclaimedContracts = (await _unitOfWork.ReadRepository<MonthlyContract>()
            .FindAsync(c => c.BookerId == null && c.CustomerPhone != string.Empty))
            .Where(c => string.Equals(PhoneNormalizer.Normalize(c.CustomerPhone), normalized, StringComparison.Ordinal))
            .ToList();

        foreach (var contract in unclaimedContracts)
        {
            contract.BookerId = userId;
            contract.CustomerPhone = normalized;
            _unitOfWork.WriteRepository<MonthlyContract>().Update(contract);
        }

        if (unclaimedBookings.Count > 0 || unclaimedContracts.Count > 0)
        {
            await _unitOfWork.CompleteAsync();
        }

        return linkedCount;
    }
}
