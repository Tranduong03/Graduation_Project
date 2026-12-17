using System.Globalization;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Application.Services.Owner;

internal static class OwnerVenueAccessHelper
{
    public static async Task<Venue> EnsureVenueOwnershipAsync(IUnitOfWork unitOfWork, Guid venueId, Guid ownerId)
    {
        var venue = await unitOfWork.Repository<Venue>().GetByIdAsync(venueId)
            ?? throw new NotFoundException("Venue not found.", ErrorCodes.OwnerVenueNotFound);

        if (venue.OwnerId != ownerId)
        {
            throw new ForbiddenException("Unauthorized access to venue.", ErrorCodes.OwnerVenueUnauthorized);
        }

        return venue;
    }

    public static void EnsureSportTypeSupported(Venue venue, string sportType)
    {
        var isValidSport = venue.SportTypes != null &&
            venue.SportTypes.Any(s => s.Equals(sportType, StringComparison.OrdinalIgnoreCase));

        if (!isValidSport)
        {
            throw new BadRequestException(
                $"Venue does not support the sport type: {sportType}",
                ErrorCodes.OwnerVenueUnsupportedSportType,
                sportType);
        }
    }

    public static TimeSpan ParseTimeOfDayOrThrow(string? raw, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(raw) ||
            !TimeSpan.TryParse(raw.Trim(), CultureInfo.InvariantCulture, out var parsed) ||
            parsed < TimeSpan.Zero ||
            parsed >= TimeSpan.FromDays(1))
        {
            throw new BadRequestException($"Giờ không hợp lệ cho {fieldName}.");
        }

        return parsed;
    }
}
