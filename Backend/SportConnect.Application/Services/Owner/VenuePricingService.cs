using SportConnect.Application.DTOs.Owner;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Owner;

public class VenuePricingService : IVenuePricingService
{
    private readonly IUnitOfWork _unitOfWork;

    public VenuePricingService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<PriceRuleDto>> GetPriceRulesAsync(Guid venueId, Guid ownerId)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var rules = await _unitOfWork.ReadRepository<PriceRule>().FindAsync(p => p.VenueId == venueId);
        return rules.Select(p => new PriceRuleDto
        {
            Id = p.Id,
            DayOfWeek = p.DayOfWeek,
            StartHour = p.StartHour.ToString(@"hh\:mm"),
            EndHour = p.EndHour.ToString(@"hh\:mm"),
            Price = p.Price,
            Description = p.Description,
            SportType = p.SportType
        }).ToList();
    }

    public async Task<bool> UpsertPriceRulesAsync(Guid venueId, Guid ownerId, List<UpsertPriceRuleDto> dtos)
    {
        ArgumentNullException.ThrowIfNull(dtos);

        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var newRules = new List<PriceRule>(dtos.Count);
        foreach (var dto in dtos)
        {
            if (dto == null)
            {
                throw new BadRequestException("Thông tin bảng giá không hợp lệ.");
            }

            if (dto.DayOfWeek.HasValue && (dto.DayOfWeek.Value < 0 || dto.DayOfWeek.Value > 6))
            {
                throw new BadRequestException("Ngày trong tuần không hợp lệ (chỉ nhận 0..6 hoặc null).");
            }

            if (dto.Price < 0)
            {
                throw new BadRequestException("Giá sân không được nhỏ hơn 0.");
            }

            var startHour = OwnerVenueAccessHelper.ParseTimeOfDayOrThrow(dto.StartHour, nameof(dto.StartHour));
            var endHour = OwnerVenueAccessHelper.ParseTimeOfDayOrThrow(dto.EndHour, nameof(dto.EndHour));
            if (endHour <= startHour)
            {
                throw new BadRequestException("Giờ kết thúc của bảng giá phải lớn hơn giờ bắt đầu.");
            }

            newRules.Add(new PriceRule
            {
                VenueId = venueId,
                DayOfWeek = dto.DayOfWeek,
                StartHour = startHour,
                EndHour = endHour,
                Price = dto.Price,
                Description = dto.Description,
                SportType = dto.SportType ?? string.Empty
            });
        }

        var existingRules = (await _unitOfWork.ReadRepository<PriceRule>()
            .FindAsync(p => p.VenueId == venueId))
            .ToList();

        if (existingRules.Count > 0)
        {
            _unitOfWork.WriteRepository<PriceRule>().RemoveRange(existingRules);
        }

        if (newRules.Count > 0)
        {
            await _unitOfWork.WriteRepository<PriceRule>().AddRangeAsync(newRules);
        }

        await _unitOfWork.CompleteAsync();
        return true;
    }
}
