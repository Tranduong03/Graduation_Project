using SportConnect.Application.DTOs.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Owner;

public class VenueManagementService : IVenueManagementService
{
    private readonly IUnitOfWork _unitOfWork;

    public VenueManagementService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<VenueDto>> GetMyVenuesAsync(Guid ownerId)
    {
        var venues = (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => v.OwnerId == ownerId)).ToList();
        if (venues.Count == 0)
        {
            return new List<VenueDto>();
        }

        var venueIds = venues.Select(v => v.Id).Distinct().ToList();
        var allImages = await _unitOfWork.ReadRepository<VenueImage>().FindAsync(vi => venueIds.Contains(vi.VenueId));
        var imagesByVenue = allImages.GroupBy(vi => vi.VenueId).ToDictionary(g => g.Key, g => g.ToList());

        return venues.Select(v =>
            MapToVenueDto(v, imagesByVenue.GetValueOrDefault(v.Id, new List<VenueImage>())));
    }

    public async Task<VenueDto?> GetVenueDetailAsync(Guid venueId, Guid ownerId)
    {
        var venue = (await _unitOfWork.ReadRepository<Venue>()
            .FindAsync(v => v.Id == venueId && v.OwnerId == ownerId))
            .FirstOrDefault();

        if (venue == null)
        {
            return null;
        }

        var images = (await _unitOfWork.ReadRepository<VenueImage>().FindAsync(vi => vi.VenueId == venueId)).ToList();
        return MapToVenueDto(venue, images);
    }

    public async Task<VenueDto?> UpdateVenueAsync(Guid venueId, Guid ownerId, UpdateVenueDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);
        if (string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Cơ sở đang bị quản trị viên đình chỉ hoạt động.", ErrorCodes.OwnerVenueSuspended);
        }

        var startHour = OwnerVenueAccessHelper.ParseTimeOfDayOrThrow(dto.OperatingStartHour, nameof(dto.OperatingStartHour));
        var endHour = OwnerVenueAccessHelper.ParseTimeOfDayOrThrow(dto.OperatingEndHour, nameof(dto.OperatingEndHour));
        if (endHour <= startHour)
        {
            throw new Core.Exceptions.BadRequestException("Giờ đóng cửa phải lớn hơn giờ mở cửa.");
        }

        venue.Name = dto.Name;
        venue.Address = dto.Address;
        venue.Description = dto.Description;
        venue.ContactPhone = dto.ContactPhone;
        venue.ContactPhone2 = dto.ContactPhone2;
        venue.BankQrUrl = dto.BankQrUrl;
        venue.BankName = dto.BankName;
        venue.BankAccountNumber = dto.BankAccountNumber;
        venue.BankAccountName = dto.BankAccountName;
        venue.OperatingStartHour = startHour;
        venue.OperatingEndHour = endHour;
        if (dto.AllowOnlineBooking.HasValue)
        {
            venue.AllowOnlineBooking = dto.AllowOnlineBooking.Value;
        }
        if (dto.ZaloContact != null)
        {
            venue.ZaloContact = string.IsNullOrWhiteSpace(dto.ZaloContact) ? null : dto.ZaloContact.Trim();
        }
        venue.SportTypes = dto.SportTypes ?? new List<string>();

        _unitOfWork.WriteRepository<Venue>().Update(venue);
        await _unitOfWork.CompleteAsync();

        return await GetVenueDetailAsync(venueId, ownerId);
    }

    public async Task<VenueDto> UpdateVenueStatusAsync(Guid venueId, Guid ownerId, string status)
    {
        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);
        if (string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "Cơ sở đang bị quản trị viên đình chỉ hoạt động, không thể tự mở lại.",
                ErrorCodes.OwnerVenueSuspended);
        }

        var currentAllowed = string.Equals(venue.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(venue.Status, "INACTIVE", StringComparison.OrdinalIgnoreCase);

        var normalizedTarget = (status ?? string.Empty).Trim().ToUpperInvariant();
        var targetAllowed = normalizedTarget is "ACTIVE" or "INACTIVE";

        if (!currentAllowed || !targetAllowed)
        {
            throw new BadRequestException(
                "Chỉ có thể chuyển trạng thái cơ sở giữa ACTIVE và INACTIVE.",
                ErrorCodes.OwnerVenueInvalidStatusTransition);
        }

        venue.Status = normalizedTarget;
        _unitOfWork.WriteRepository<Venue>().Update(venue);
        await _unitOfWork.CompleteAsync();

        return (await GetVenueDetailAsync(venueId, ownerId))!;
    }

    public async Task<VenueDto> UpdateOnlineBookingSettingAsync(
        Guid venueId,
        Guid ownerId,
        bool allowOnlineBooking,
        string? zaloContact)
    {
        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);
        if (string.Equals(venue.Status, VenueStatuses.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "Cơ sở đang bị quản trị viên đình chỉ hoạt động.",
                ErrorCodes.OwnerVenueSuspended);
        }

        venue.AllowOnlineBooking = allowOnlineBooking;
        if (zaloContact != null)
        {
            venue.ZaloContact = string.IsNullOrWhiteSpace(zaloContact) ? null : zaloContact.Trim();
        }

        _unitOfWork.WriteRepository<Venue>().Update(venue);
        await _unitOfWork.CompleteAsync();

        return (await GetVenueDetailAsync(venueId, ownerId))!;
    }

    private static VenueDto MapToVenueDto(Venue venue, IEnumerable<VenueImage> images)
    {
        return new VenueDto
        {
            Id = venue.Id,
            Name = venue.Name,
            Address = venue.Address,
            Description = venue.Description,
            OperatingStartHour = venue.OperatingStartHour.ToString(@"hh\:mm"),
            OperatingEndHour = venue.OperatingEndHour.ToString(@"hh\:mm"),
            Status = venue.Status,
            AllowOnlineBooking = venue.AllowOnlineBooking,
            ZaloContact = venue.ZaloContact,
            SuspendReason = venue.SuspendReason,
            VenueScale = venue.VenueScale,
            ContactPhone = venue.ContactPhone,
            ContactPhone2 = venue.ContactPhone2,
            BankQrUrl = venue.BankQrUrl,
            BankName = venue.BankName,
            BankAccountNumber = venue.BankAccountNumber,
            BankAccountName = venue.BankAccountName,
            SportTypes = venue.SportTypes,
            Images = images.Select(img => new VenueImageDto
            {
                Id = img.Id,
                ImageUrl = img.ImageUrl,
                ImageType = img.ImageType
            }).ToList()
        };
    }
}
