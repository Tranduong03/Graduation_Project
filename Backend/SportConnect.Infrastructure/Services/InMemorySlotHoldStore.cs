using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

/// <summary>
/// Lưu trữ giữ chỗ tạm (Soft-Lock) trên bộ nhớ an toàn đa luồng.
/// Tách qua ISlotHoldStore để có thể thay thế bằng Redis Distributed Lock khi mở rộng multi-instance.
/// </summary>
public class InMemorySlotHoldStore : ISlotHoldStore
{
    private readonly object _gate = new();
    private readonly List<SlotHoldEntry> _holds = new();
    private readonly Func<DateTime> _utcNow;

    public InMemorySlotHoldStore()
        : this(() => DateTime.UtcNow)
    {
    }

    public InMemorySlotHoldStore(Func<DateTime> utcNow)
    {
        _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
    }

    public Task<SlotHoldAcquireResult> TryAcquireAsync(
        Guid venueId,
        Guid userId,
        IReadOnlyCollection<SlotRangeDto> slots,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        if (slots == null || slots.Count == 0)
        {
            return Task.FromResult(new SlotHoldAcquireResult(true, _utcNow().Add(ttl), null));
        }

        lock (_gate)
        {
            var now = _utcNow();
            RemoveExpiredLocked(now);

            // Kiểm tra xung đột với hold của user khác trước (atomic all-or-nothing)
            foreach (var slot in slots)
            {
                var conflict = _holds.FirstOrDefault(h =>
                    h.CourtId == slot.CourtId &&
                    h.UserId != userId &&
                    h.StartTime < slot.EndTime &&
                    h.EndTime > slot.StartTime);

                if (conflict != null)
                {
                    return Task.FromResult(new SlotHoldAcquireResult(false, null, conflict));
                }
            }

            var expiresAt = now.Add(ttl);

            // Xóa các hold cũ trùng overlap của chính user này (làm mới TTL)
            foreach (var slot in slots)
            {
                _holds.RemoveAll(h =>
                    h.UserId == userId &&
                    h.CourtId == slot.CourtId &&
                    h.StartTime < slot.EndTime &&
                    h.EndTime > slot.StartTime);

                _holds.Add(new SlotHoldEntry(
                    venueId,
                    slot.CourtId,
                    slot.StartTime,
                    slot.EndTime,
                    userId,
                    expiresAt));
            }

            return Task.FromResult(new SlotHoldAcquireResult(true, expiresAt, null));
        }
    }

    public Task<IReadOnlyList<SlotHoldEntry>> ReleaseByUserAsync(
        Guid userId,
        Guid? venueId = null,
        IReadOnlyCollection<SlotRangeDto>? slots = null,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var now = _utcNow();
            RemoveExpiredLocked(now);

            var toRemove = _holds.Where(h =>
            {
                if (h.UserId != userId) return false;
                if (venueId.HasValue && h.VenueId != venueId.Value) return false;
                if (slots != null && slots.Count > 0)
                {
                    return slots.Any(s =>
                        s.CourtId == h.CourtId &&
                        s.StartTime < h.EndTime &&
                        s.EndTime > h.StartTime);
                }
                return true;
            }).ToList();

            foreach (var item in toRemove)
            {
                _holds.Remove(item);
            }

            return Task.FromResult<IReadOnlyList<SlotHoldEntry>>(toRemove);
        }
    }

    public Task<IReadOnlyList<SlotHoldEntry>> ReleaseCourtOverlapForUserAsync(
        Guid userId,
        Guid courtId,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var now = _utcNow();
            RemoveExpiredLocked(now);

            var toRemove = _holds.Where(h =>
                h.UserId == userId &&
                h.CourtId == courtId &&
                h.StartTime < endTime &&
                h.EndTime > startTime).ToList();

            foreach (var item in toRemove)
            {
                _holds.Remove(item);
            }

            return Task.FromResult<IReadOnlyList<SlotHoldEntry>>(toRemove);
        }
    }

    public IReadOnlyList<SlotHoldEntry> GetActiveHolds(IEnumerable<Guid> courtIds, DateTime date)
    {
        var courtSet = courtIds.ToHashSet();
        if (courtSet.Count == 0)
        {
            return Array.Empty<SlotHoldEntry>();
        }

        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        lock (_gate)
        {
            var now = _utcNow();
            RemoveExpiredLocked(now);

            return _holds
                .Where(h =>
                    courtSet.Contains(h.CourtId) &&
                    h.StartTime < dayEnd &&
                    h.EndTime > dayStart)
                .ToList();
        }
    }

    public bool IsHeldByAnotherUser(Guid courtId, DateTime startTime, DateTime endTime, Guid userId)
    {
        lock (_gate)
        {
            var now = _utcNow();
            RemoveExpiredLocked(now);

            return _holds.Any(h =>
                h.CourtId == courtId &&
                h.UserId != userId &&
                h.StartTime < endTime &&
                h.EndTime > startTime);
        }
    }

    public IReadOnlyList<SlotHoldEntry> PurgeExpired()
    {
        lock (_gate)
        {
            var now = _utcNow();
            var expired = _holds.Where(h => h.ExpiresAtUtc <= now).ToList();
            if (expired.Count > 0)
            {
                _holds.RemoveAll(h => h.ExpiresAtUtc <= now);
            }
            return expired;
        }
    }

    private void RemoveExpiredLocked(DateTime now)
    {
        _holds.RemoveAll(h => h.ExpiresAtUtc <= now);
    }
}
