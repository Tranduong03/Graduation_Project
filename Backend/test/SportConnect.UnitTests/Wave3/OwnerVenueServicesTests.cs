using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Services.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.UnitTests.Wave3;

public class OwnerVenueServicesTests
{
    [Fact]
    public async Task FourSegregatedOwnerServices_ManageVenueImagesCourtsAndPricingWithOwnershipChecks()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var intruderId = Guid.NewGuid();
        var venue = new Venue
        {
            OwnerId = ownerId,
            Name = "Cơ sở A",
            Address = "Quận 1",
            OperatingStartHour = new TimeSpan(6, 0, 0),
            OperatingEndHour = new TimeSpan(22, 0, 0),
            SportTypes = new List<string> { "Cầu lông", "Pickleball" }
        };
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        IVenueManagementService venueService = new VenueManagementService(uow);
        IVenueImageService imageService = new VenueImageService(uow);
        ICourtManagementService courtService = new CourtManagementService(uow);
        IVenuePricingService pricingService = new VenuePricingService(uow);

        // 1. VenueManagementService
        (await venueService.GetMyVenuesAsync(ownerId)).Should().ContainSingle();
        (await venueService.GetMyVenuesAsync(intruderId)).Should().BeEmpty();
        (await venueService.GetVenueDetailAsync(venue.Id, intruderId)).Should().BeNull();
        (await Assert.ThrowsAsync<ForbiddenException>(() =>
            venueService.UpdateVenueAsync(venue.Id, intruderId, new UpdateVenueDto { Name = "Hacked" })))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueUnauthorized);

        var updatedVenue = await venueService.UpdateVenueAsync(venue.Id, ownerId, new UpdateVenueDto
        {
            Name = "Cơ sở A Pro",
            Address = "Quận 1 VIP",
            OperatingStartHour = "05:30",
            OperatingEndHour = "23:00",
            SportTypes = new List<string> { "Cầu lông", "Pickleball" }
        });
        updatedVenue!.Name.Should().Be("Cơ sở A Pro");
        updatedVenue.OperatingStartHour.Should().Be("05:30");

        // 2. VenueImageService
        var image = await imageService.AddVenueImageAsync(venue.Id, ownerId, new AddVenueImageDto { ImageUrl = "/a.png", ImageType = "" });
        image.ImageType.Should().Be("Gallery");
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            imageService.DeleteVenueImageAsync(venue.Id, ownerId, Guid.NewGuid())))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueImageNotFound);
        (await imageService.DeleteVenueImageAsync(venue.Id, ownerId, image.Id)).Should().BeTrue();

        // 3. CourtManagementService
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            courtService.AddCourtAsync(venue.Id, ownerId, new CreateCourtDto { CourtName = "C", SportType = "Golf" })))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueUnsupportedSportType);

        var court = await courtService.AddCourtAsync(venue.Id, ownerId, new CreateCourtDto { CourtName = "Sân 1", SportType = "" });
        court.SportType.Should().Be("Cầu lông");
        court.Status.Should().Be("AVAILABLE");

        var updatedCourt = await courtService.UpdateCourtAsync(venue.Id, court.Id, ownerId, new UpdateCourtDto
        {
            CourtName = "Sân 1 VIP",
            Status = "MAINTENANCE",
            SportType = "Pickleball"
        });
        updatedCourt.SportType.Should().Be("Pickleball");
        (await courtService.GetCourtsAsync(venue.Id, ownerId)).Should().ContainSingle(c => c.CourtName == "Sân 1 VIP");
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            courtService.DeleteCourtAsync(venue.Id, Guid.NewGuid(), ownerId)))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueCourtNotFound);
        (await courtService.DeleteCourtAsync(venue.Id, court.Id, ownerId)).Should().BeTrue();

        // 4. VenuePricingService
        (await Assert.ThrowsAsync<ForbiddenException>(() =>
            pricingService.UpsertPriceRulesAsync(venue.Id, intruderId, new List<UpsertPriceRuleDto>())))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueUnauthorized);

        (await pricingService.UpsertPriceRulesAsync(venue.Id, ownerId, new List<UpsertPriceRuleDto>
        {
            new() { DayOfWeek = null, StartHour = "06:00", EndHour = "22:00", Price = 100000m, SportType = "Cầu lông" }
        })).Should().BeTrue();
        (await pricingService.GetPriceRulesAsync(venue.Id, ownerId)).Should().ContainSingle(p => p.Price == 100000m);
    }

    [Fact]
    public void ServiceCollection_ResolvesBookingOwnerBookingAndAllOwnerVenueServices()
    {
        var services = new ServiceCollection();
        services.AddScoped<IUnitOfWork>(_ => Mock.Of<IUnitOfWork>());
        services.AddScoped<IPricingRuleSelector, PricingRuleSelector>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IOwnerBookingService, OwnerBookingService>();
        services.AddScoped<IVenueManagementService, VenueManagementService>();
        services.AddScoped<IVenueImageService, VenueImageService>();
        services.AddScoped<ICourtManagementService, CourtManagementService>();
        services.AddScoped<IVenuePricingService, VenuePricingService>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IPricingRuleSelector>().Should().BeOfType<PricingRuleSelector>();
        scope.ServiceProvider.GetRequiredService<IBookingService>().Should().BeOfType<BookingService>();
        scope.ServiceProvider.GetRequiredService<IOwnerBookingService>().Should().BeOfType<OwnerBookingService>();
        scope.ServiceProvider.GetRequiredService<IVenueManagementService>().Should().BeOfType<VenueManagementService>();
        scope.ServiceProvider.GetRequiredService<IVenueImageService>().Should().BeOfType<VenueImageService>();
        scope.ServiceProvider.GetRequiredService<ICourtManagementService>().Should().BeOfType<CourtManagementService>();
        scope.ServiceProvider.GetRequiredService<IVenuePricingService>().Should().BeOfType<VenuePricingService>();
    }

    [Fact]
    public async Task OwnerVenueServices_EnforceCrossVenueIdorAndTimeSpanPriceValidation()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var venueAId = Guid.NewGuid();
        var venueBId = Guid.NewGuid();
        var courtInBId = Guid.NewGuid();
        var imageInBId = Guid.NewGuid();

        db.Venues.AddRange(
            new Venue { Id = venueAId, OwnerId = ownerId, Name = "A", Address = "Addr", SportTypes = new List<string> { "Cầu lông" } },
            new Venue { Id = venueBId, OwnerId = ownerId, Name = "B", Address = "Addr", SportTypes = new List<string> { "Cầu lông" } });
        db.Courts.Add(new Court { Id = courtInBId, VenueId = venueBId, CourtName = "Court B" });
        db.VenueImages.Add(new VenueImage { Id = imageInBId, VenueId = venueBId, ImageUrl = "/b.png" });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var venueService = new VenueManagementService(uow);
        var imageService = new VenueImageService(uow);
        var courtService = new CourtManagementService(uow);
        var pricingService = new VenuePricingService(uow);

        // Cross-venue IDOR: image/court belongs to venueB, accessed via venueA -> 404
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            imageService.DeleteVenueImageAsync(venueAId, ownerId, imageInBId)))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueImageNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            courtService.UpdateCourtAsync(venueAId, courtInBId, ownerId, new UpdateCourtDto { CourtName = "X", Status = "AVAILABLE" })))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueCourtNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            courtService.DeleteCourtAsync(venueAId, courtInBId, ownerId)))
            .ErrorCode.Should().Be(ErrorCodes.OwnerVenueCourtNotFound);

        // Malformed / >=24h / inverted OperatingHours throw BadRequestException (400), never FormatException (500)
        await Assert.ThrowsAsync<BadRequestException>(() =>
            venueService.UpdateVenueAsync(venueAId, ownerId, new UpdateVenueDto { Name = "A", Address = "Addr", OperatingStartHour = "bad", OperatingEndHour = "22:00" }));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            venueService.UpdateVenueAsync(venueAId, ownerId, new UpdateVenueDto { Name = "A", Address = "Addr", OperatingStartHour = "08:00", OperatingEndHour = "24:00" }));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            venueService.UpdateVenueAsync(venueAId, ownerId, new UpdateVenueDto { Name = "A", Address = "Addr", OperatingStartHour = "22:00", OperatingEndHour = "08:00" }));

        // Invalid price rules throw BadRequestException (400)
        await Assert.ThrowsAsync<BadRequestException>(() =>
            pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto> { new() { StartHour = "bad", EndHour = "22:00", Price = 50000m } }));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto> { new() { StartHour = "18:00", EndHour = "16:00", Price = 50000m } }));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto> { new() { StartHour = "06:00", EndHour = "12:00", Price = -100m } }));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto> { new() { DayOfWeek = 9, StartHour = "06:00", EndHour = "12:00", Price = 50000m } }));

        // Upsert empty list clears rules cleanly
        await pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto> { new() { StartHour = "06:00", EndHour = "12:00", Price = 50000m } });
        (await pricingService.GetPriceRulesAsync(venueAId, ownerId)).Should().ContainSingle();
        await pricingService.UpsertPriceRulesAsync(venueAId, ownerId, new List<UpsertPriceRuleDto>());
        (await pricingService.GetPriceRulesAsync(venueAId, ownerId)).Should().BeEmpty();
    }
}
