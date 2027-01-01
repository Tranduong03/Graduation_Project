using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;

namespace SportConnect.Application.Services.Owner;

public class CourtBlockService : ICourtBlockService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBookingRealtimePublisher? _realtimePublisher;
    private readonly ISlotHoldStore? _slotHoldStore;

    public CourtBlockService(
        IUnitOfWork unitOfWork,
        IBookingRealtimePublisher? realtimePublisher = null,
        ISlotHoldStore? slotHoldStore = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
        _realtimePublisher = realtimePublisher;
        _slotHoldStore = slotHoldStore;
    }

    public async Task<List<CourtBlockDto>> GetBlocksAsync(Guid venueId, Guid ownerId, DateTime? from = null, DateTime? to = null)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var blocks = (await _unitOfWork.ReadRepository<CourtBlock>()
            .FindAsync(b => b.VenueId == venueId))
            .Where(b => (!from.HasValue || b.EndTime > from.Value) && (!to.HasValue || b.StartTime < to.Value))
            .OrderByDescending(b => b.StartTime)
            .ToList();

        var courtsById = (await _unitOfWork.ReadRepository<Court>()
            .FindAsync(c => c.VenueId == venueId))
            .ToDictionary(c => c.Id, c => c.CourtName);

        return blocks.Select(b => MapToDto(b, courtsById)).ToList();
    }

    public async Task<CourtBlockDto> CreateBlockAsync(Guid venueId, Guid ownerId, CreateCourtBlockDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);
        if (string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Cơ sở đang bị quản trị viên đình chỉ hoạt động.", ErrorCodes.OwnerVenueSuspended);
        }

        if (dto.EndTime <= dto.StartTime)
        {
            throw new BadRequestException("Thời gian kết thúc khóa phải lớn hơn thời gian bắt đầu.", ErrorCodes.BookingInvalidTimeRange);
        }

        var venueCourts = (await _unitOfWork.ReadRepository<Court>()
            .FindAsync(c => c.VenueId == venueId))
            .ToList();
        var courtsById = venueCourts.ToDictionary(c => c.Id, c => c.CourtName);

        List<Guid> affectedCourtIds;
        if (dto.CourtId.HasValue && dto.CourtId.Value != Guid.Empty)
        {
            if (!courtsById.ContainsKey(dto.CourtId.Value))
            {
                throw new NotFoundException("Không tìm thấy sân con trong cơ sở này.", ErrorCodes.OwnerVenueCourtNotFound);
            }
            affectedCourtIds = [dto.CourtId.Value];
        }
        else
        {
            affectedCourtIds = venueCourts.Select(c => c.Id).ToList();
        }

        var block = new CourtBlock
        {
            VenueId = venueId,
            CourtId = dto.CourtId == Guid.Empty ? null : dto.CourtId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            BlockType = string.IsNullOrWhiteSpace(dto.BlockType) ? "MAINTENANCE" : dto.BlockType.Trim().ToUpperInvariant(),
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
            CreatedByOwnerId = ownerId,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var cid in affectedCourtIds.OrderBy(id => id))
            {
                await _unitOfWork.AcquireAppLockAsync($"booking:court:{cid}");
            }

            if (_slotHoldStore != null)
            {
                foreach (var cid in affectedCourtIds)
                {
                    if (_slotHoldStore.IsHeldByAnotherUser(cid, dto.StartTime, dto.EndTime, ownerId))
                    {
                        throw new BadRequestException(
                            "Khung giờ này đang có khách giữ chỗ để thanh toán. Vui lòng thử lại sau ít phút.",
                            ErrorCodes.BookingSlotHeldByOther);
                    }
                }
            }

            var nowUtc = DateTime.UtcNow;
            if (affectedCourtIds.Count > 0)
            {
                var overlappingBookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
                    affectedCourtIds.Contains(b.CourtId) &&
                    b.Status != "CANCELLED" &&
                    b.StartTime < dto.EndTime &&
                    b.EndTime > dto.StartTime))
                    .Where(b => !(string.Equals(b.Status, "HOLDING", StringComparison.OrdinalIgnoreCase) &&
                                  b.HoldExpiresAt.HasValue &&
                                  b.HoldExpiresAt.Value <= nowUtc))
                    .ToList();

                if (overlappingBookings.Count > 0)
                {
                    throw new BadRequestException(
                        "Khung giờ khóa bị trùng với đơn đặt sân đang hoạt động. Vui lòng hủy đơn có lý do trước.",
                        ErrorCodes.CourtBlockConflictWithBooking);
                }
            }

            await _unitOfWork.WriteRepository<CourtBlock>().AddAsync(block);
            await _unitOfWork.CompleteAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        await PublishBlockEventsAsync(venueId, affectedCourtIds, block.StartTime, block.EndTime, ownerId, "BLOCKED");
        return MapToDto(block, courtsById);
    }

    public async Task<bool> DeleteBlockAsync(Guid venueId, Guid blockId, Guid ownerId)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var block = (await _unitOfWork.ReadRepository<CourtBlock>()
            .FindAsync(b => b.Id == blockId && b.VenueId == venueId))
            .FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy khung giờ khóa sân.", ErrorCodes.CourtBlockNotFound);

        List<Guid> affectedCourtIds = block.CourtId.HasValue
            ? [block.CourtId.Value]
            : (await _unitOfWork.ReadRepository<Court>().FindAsync(c => c.VenueId == venueId)).Select(c => c.Id).ToList();

        _unitOfWork.WriteRepository<CourtBlock>().Remove(block);
        await _unitOfWork.CompleteAsync();

        await PublishBlockEventsAsync(venueId, affectedCourtIds, block.StartTime, block.EndTime, ownerId, "RELEASED");
        return true;
    }

    private async Task PublishBlockEventsAsync(
        Guid venueId,
        List<Guid> courtIds,
        DateTime startTime,
        DateTime endTime,
        Guid ownerId,
        string eventType)
    {
        if (_realtimePublisher == null || courtIds.Count == 0)
        {
            return;
        }

        var events = new List<SlotAvailabilityEventDto>();
        for (var day = startTime.Date; day <= endTime.Date; day = day.AddDays(1))
        {
            var dayStart = day == startTime.Date ? startTime : day;
            var dayEnd = day == endTime.Date ? endTime : day.AddDays(1);
            if (dayEnd <= dayStart) continue;

            foreach (var courtId in courtIds)
            {
                events.Add(new SlotAvailabilityEventDto
                {
                    VenueId = venueId,
                    Date = day.ToString("yyyy-MM-dd"),
                    CourtId = courtId,
                    StartTime = dayStart,
                    EndTime = dayEnd,
                    UserId = ownerId,
                    HoldExpiresAt = null,
                    EventType = eventType
                });
            }
        }

        if (events.Count > 0)
        {
            await _realtimePublisher.PublishSlotEventsAsync(events);
        }
    }

    private static CourtBlockDto MapToDto(CourtBlock b, Dictionary<Guid, string> courtsById) => new()
    {
        Id = b.Id,
        VenueId = b.VenueId,
        CourtId = b.CourtId,
        CourtName = b.CourtId.HasValue && courtsById.TryGetValue(b.CourtId.Value, out var name) ? name : "Toàn bộ cơ sở",
        StartTime = b.StartTime,
        EndTime = b.EndTime,
        BlockType = b.BlockType,
        Reason = b.Reason,
        CreatedAt = b.CreatedAt
    };
}
