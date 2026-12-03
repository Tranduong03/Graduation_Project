using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Interfaces;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;

namespace SportConnect.Application.Services;

public class OwnerVenueService : IOwnerVenueService
{
    private readonly IUnitOfWork _unitOfWork;

    public OwnerVenueService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private async Task<Venue> EnsureVenueOwnershipAsync(Guid venueId, Guid ownerId)
    {
        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(venueId);
        if (venue == null)
            throw new NotFoundException("Venue not found.", ErrorCodes.OwnerVenueNotFound);
        if (venue.OwnerId != ownerId)
            throw new ForbiddenException("Unauthorized access to venue.", ErrorCodes.OwnerVenueUnauthorized);
        return venue;
    }

    private static void EnsureSportTypeSupported(Venue venue, string sportType)
    {
        var isValidSport = venue.SportTypes.Any(s => s.Equals(sportType, StringComparison.OrdinalIgnoreCase));
        if (!isValidSport)
        {
            throw new BadRequestException(
                $"Venue does not support the sport type: {sportType}",
                ErrorCodes.OwnerVenueUnsupportedSportType,
                sportType);
        }
    }

    public async Task<IEnumerable<VenueDto>> GetMyVenuesAsync(Guid ownerId)
    {
        var venues = (await _unitOfWork.Repository<Venue>().FindAsync(v => v.OwnerId == ownerId)).ToList();
        if (!venues.Any()) return new List<VenueDto>();

        var venueIds = venues.Select(v => v.Id).ToList();
        var allImages = await _unitOfWork.Repository<VenueImage>().FindAsync(vi => venueIds.Contains(vi.VenueId));
        var imagesByVenue = allImages.GroupBy(vi => vi.VenueId).ToDictionary(g => g.Key, g => g.ToList());

        return venues.Select(v => new VenueDto
        {
            Id = v.Id,
            Name = v.Name,
            Address = v.Address,
            Description = v.Description,
            OperatingStartHour = v.OperatingStartHour.ToString(@"hh\:mm"),
            OperatingEndHour = v.OperatingEndHour.ToString(@"hh\:mm"),
            Status = v.Status,
            VenueScale = v.VenueScale,
            ContactPhone = v.ContactPhone,
            ContactPhone2 = v.ContactPhone2,
            BankQrUrl = v.BankQrUrl,
            SportTypes = v.SportTypes,
            Images = imagesByVenue.GetValueOrDefault(v.Id, new List<VenueImage>())
                .Select(img => new VenueImageDto
                {
                    Id = img.Id,
                    ImageUrl = img.ImageUrl,
                    ImageType = img.ImageType
                }).ToList()
        });
    }

    public async Task<VenueDto?> GetVenueDetailAsync(Guid venueId, Guid ownerId)
    {
        var venues = await _unitOfWork.Repository<Venue>().FindAsync(v => v.Id == venueId && v.OwnerId == ownerId);
        var v = venues.FirstOrDefault();
        if (v == null) return null;

        var images = await _unitOfWork.Repository<VenueImage>().FindAsync(vi => vi.VenueId == venueId);

        return new VenueDto
        {
            Id = v.Id,
            Name = v.Name,
            Address = v.Address,
            Description = v.Description,
            OperatingStartHour = v.OperatingStartHour.ToString(@"hh\:mm"),
            OperatingEndHour = v.OperatingEndHour.ToString(@"hh\:mm"),
            Status = v.Status,
            VenueScale = v.VenueScale,
            ContactPhone = v.ContactPhone,
            ContactPhone2 = v.ContactPhone2,
            BankQrUrl = v.BankQrUrl,
            SportTypes = v.SportTypes,
            Images = images.Select(img => new VenueImageDto
            {
                Id = img.Id,
                ImageUrl = img.ImageUrl,
                ImageType = img.ImageType
            }).ToList()
        };
    }

    public async Task<VenueDto?> UpdateVenueAsync(Guid venueId, Guid ownerId, UpdateVenueDto dto)
    {
        var venue = await EnsureVenueOwnershipAsync(venueId, ownerId);

        venue.Name = dto.Name;
        venue.Address = dto.Address;
        venue.Description = dto.Description;
        venue.ContactPhone = dto.ContactPhone;
        venue.ContactPhone2 = dto.ContactPhone2;
        venue.BankQrUrl = dto.BankQrUrl;
        venue.OperatingStartHour = TimeSpan.Parse(dto.OperatingStartHour);
        venue.OperatingEndHour = TimeSpan.Parse(dto.OperatingEndHour);
        venue.SportTypes = dto.SportTypes;

        _unitOfWork.Repository<Venue>().Update(venue);
        await _unitOfWork.CompleteAsync();

        return await GetVenueDetailAsync(venueId, ownerId);
    }

    public async Task<VenueImageDto> AddVenueImageAsync(Guid venueId, Guid ownerId, AddVenueImageDto dto)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        var venueImage = new VenueImage
        {
            VenueId = venueId,
            ImageUrl = dto.ImageUrl,
            ImageType = string.IsNullOrWhiteSpace(dto.ImageType) ? "Gallery" : dto.ImageType
        };

        await _unitOfWork.Repository<VenueImage>().AddAsync(venueImage);
        await _unitOfWork.CompleteAsync();

        return new VenueImageDto
        {
            Id = venueImage.Id,
            ImageUrl = venueImage.ImageUrl,
            ImageType = venueImage.ImageType
        };
    }

    public async Task<bool> DeleteVenueImageAsync(Guid venueId, Guid ownerId, Guid imageId)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        var image = await _unitOfWork.Repository<VenueImage>().GetByIdAsync(imageId);
        if (image == null || image.VenueId != venueId)
            throw new NotFoundException("Image not found in this venue.", ErrorCodes.OwnerVenueImageNotFound);

        _unitOfWork.Repository<VenueImage>().Remove(image);
        await _unitOfWork.CompleteAsync();

        return true;
    }

    public async Task<IEnumerable<CourtDto>> GetCourtsAsync(Guid venueId, Guid ownerId)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        var courts = await _unitOfWork.Repository<Court>().FindAsync(c => c.VenueId == venueId);
        return courts.Select(c => new CourtDto
        {
            Id = c.Id,
            VenueId = c.VenueId,
            CourtName = c.CourtName,
            Status = c.Status,
            SportType = c.SportType
        });
    }

    public async Task<CourtDto> AddCourtAsync(Guid venueId, Guid ownerId, CreateCourtDto dto)
    {
        var venue = await EnsureVenueOwnershipAsync(venueId, ownerId);

        var sportType = dto.SportType;
        if (string.IsNullOrWhiteSpace(sportType))
        {
            sportType = venue.SportTypes.FirstOrDefault() ?? string.Empty;
        }
        else
        {
            EnsureSportTypeSupported(venue, sportType);
        }

        var court = new Court
        {
            VenueId = venueId,
            CourtName = dto.CourtName,
            SportType = sportType,
            Status = string.IsNullOrWhiteSpace(dto.Status) ? "AVAILABLE" : dto.Status,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Court>().AddAsync(court);
        await _unitOfWork.CompleteAsync();

        return new CourtDto
        {
            Id = court.Id,
            VenueId = court.VenueId,
            CourtName = court.CourtName,
            Status = court.Status,
            SportType = court.SportType
        };
    }

    public async Task<CourtDto> UpdateCourtAsync(Guid venueId, Guid courtId, Guid ownerId, UpdateCourtDto dto)
    {
        var venue = await EnsureVenueOwnershipAsync(venueId, ownerId);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(courtId);
        if (court == null || court.VenueId != venueId)
            throw new NotFoundException("Court not found in this venue.", ErrorCodes.OwnerVenueCourtNotFound);

        var sportType = dto.SportType;
        if (!string.IsNullOrWhiteSpace(sportType))
        {
            EnsureSportTypeSupported(venue, sportType);
            court.SportType = sportType;
        }

        court.CourtName = dto.CourtName;
        court.Status = dto.Status;

        _unitOfWork.Repository<Court>().Update(court);
        await _unitOfWork.CompleteAsync();

        return new CourtDto
        {
            Id = court.Id,
            VenueId = court.VenueId,
            CourtName = court.CourtName,
            Status = court.Status,
            SportType = court.SportType
        };
    }

    public async Task<bool> DeleteCourtAsync(Guid venueId, Guid courtId, Guid ownerId)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(courtId);
        if (court == null || court.VenueId != venueId)
            throw new NotFoundException("Court not found in this venue.", ErrorCodes.OwnerVenueCourtNotFound);

        _unitOfWork.Repository<Court>().Remove(court);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<IEnumerable<PriceRuleDto>> GetPriceRulesAsync(Guid venueId, Guid ownerId)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        var rules = await _unitOfWork.Repository<PriceRule>().FindAsync(p => p.VenueId == venueId);
        return rules.Select(p => new PriceRuleDto
        {
            Id = p.Id,
            DayOfWeek = p.DayOfWeek,
            StartHour = p.StartHour.ToString(@"hh\:mm"),
            EndHour = p.EndHour.ToString(@"hh\:mm"),
            Price = p.Price,
            Description = p.Description,
            SportType = p.SportType
        });
    }

    public async Task<bool> UpsertPriceRulesAsync(Guid venueId, Guid ownerId, List<UpsertPriceRuleDto> dtos)
    {
        await EnsureVenueOwnershipAsync(venueId, ownerId);

        // For simplicity, we can replace all existing rules or update them.
        // Option 1: Remove all current rules and insert new ones (safest for bulk updates)
        var existingRules = await _unitOfWork.Repository<PriceRule>().FindAsync(p => p.VenueId == venueId);
        _unitOfWork.Repository<PriceRule>().RemoveRange(existingRules);

        var newRules = dtos.Select(dto => new PriceRule
        {
            VenueId = venueId,
            DayOfWeek = dto.DayOfWeek,
            StartHour = TimeSpan.Parse(dto.StartHour),
            EndHour = TimeSpan.Parse(dto.EndHour),
            Price = dto.Price,
            Description = dto.Description,
            SportType = dto.SportType ?? string.Empty
        });

        await _unitOfWork.Repository<PriceRule>().AddRangeAsync(newRules);
        await _unitOfWork.CompleteAsync();

        return true;
    }
}
