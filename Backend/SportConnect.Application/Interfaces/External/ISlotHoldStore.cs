using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.External;

public sealed record SlotHoldEntry(
    Guid VenueId,
    Guid CourtId,
    DateTime StartTime,
    DateTime EndTime,
    Guid UserId,
    DateTime ExpiresAtUtc);

public sealed record SlotHoldAcquireResult(
    bool Succeeded,
    DateTime? ExpiresAtUtc,
    SlotHoldEntry? ConflictingHold);

public interface ISlotHoldStore
{
    Task<SlotHoldAcquireResult> TryAcquireAsync(
        Guid venueId,
        Guid userId,
        IReadOnlyCollection<SlotRangeDto> slots,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SlotHoldEntry>> ReleaseByUserAsync(
        Guid userId,
        Guid? venueId = null,
        IReadOnlyCollection<SlotRangeDto>? slots = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SlotHoldEntry>> ReleaseCourtOverlapForUserAsync(
        Guid userId,
        Guid courtId,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default);

    IReadOnlyList<SlotHoldEntry> GetActiveHolds(IEnumerable<Guid> courtIds, DateTime date);

    bool IsHeldByAnotherUser(Guid courtId, DateTime startTime, DateTime endTime, Guid userId);

    IReadOnlyList<SlotHoldEntry> PurgeExpired();
}
