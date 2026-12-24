using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.Services;

public interface ISlotHoldService
{
    Task<SlotHoldResultDto> HoldSlotsAsync(Guid userId, CreateSlotHoldDto dto, CancellationToken cancellationToken = default);
    Task ReleaseSlotsAsync(Guid userId, ReleaseSlotHoldDto dto, CancellationToken cancellationToken = default);
}
