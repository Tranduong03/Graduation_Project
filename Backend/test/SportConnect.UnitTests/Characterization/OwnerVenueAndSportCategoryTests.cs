using FluentAssertions;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Services.Owner;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Services.Admin;

namespace SportConnect.UnitTests.Characterization;

public class OwnerVenueAndSportCategoryTests
{
    [Fact]
    public async Task OwnerVenueService_EnforcesOwnershipAndManagesVenuesImagesCourtsAndPriceRules()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var venue = new Venue
        {
            OwnerId = ownerId,
            Name = "Sân A",
            Address = "Addr",
            OperatingStartHour = new TimeSpan(6, 0, 0),
            OperatingEndHour = new TimeSpan(22, 0, 0),
            SportTypes = new List<string> { "Cầu lông", "Pickleball" }
        };
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var venueService = new VenueManagementService(uow);
        var imageService = new VenueImageService(uow);
        var courtService = new CourtManagementService(uow);
        var pricingService = new VenuePricingService(uow);

        // Ownership enforcement
        (await venueService.GetMyVenuesAsync(ownerId)).Should().HaveCount(1);
        (await venueService.GetVenueDetailAsync(venue.Id, otherOwnerId)).Should().BeNull();
        await Assert.ThrowsAsync<ForbiddenException>(() => courtService.AddCourtAsync(venue.Id, otherOwnerId, new CreateCourtDto { CourtName = "X" }));
        await Assert.ThrowsAsync<ForbiddenException>(() => pricingService.UpsertPriceRulesAsync(venue.Id, otherOwnerId, new List<UpsertPriceRuleDto>()));

        // Update venue
        var updatedVenue = await venueService.UpdateVenueAsync(venue.Id, ownerId, new UpdateVenueDto
        {
            Name = "Sân A Mới",
            Address = "Addr Mới",
            OperatingStartHour = "05:30",
            OperatingEndHour = "23:00",
            SportTypes = new List<string> { "Cầu lông", "Pickleball" }
        });
        updatedVenue!.Name.Should().Be("Sân A Mới");
        updatedVenue.OperatingStartHour.Should().Be("05:30");

        // Images CRUD
        var img = await imageService.AddVenueImageAsync(venue.Id, ownerId, new AddVenueImageDto { ImageUrl = "/img.png", ImageType = "" });
        img.ImageType.Should().Be("Gallery");
        (await imageService.DeleteVenueImageAsync(venue.Id, ownerId, img.Id)).Should().BeTrue();

        // Courts validation & CRUD
        await Assert.ThrowsAsync<BadRequestException>(() => courtService.AddCourtAsync(venue.Id, ownerId, new CreateCourtDto
        {
            CourtName = "Sân Bóng Đá",
            SportType = "Bóng đá"
        }));

        var court = await courtService.AddCourtAsync(venue.Id, ownerId, new CreateCourtDto { CourtName = "Sân số 1", SportType = "" });
        court.SportType.Should().Be("Cầu lông");
        court.Status.Should().Be("AVAILABLE");

        var updatedCourt = await courtService.UpdateCourtAsync(venue.Id, court.Id, ownerId, new UpdateCourtDto
        {
            CourtName = "Sân VIP",
            Status = "MAINTENANCE",
            SportType = "Pickleball"
        });
        updatedCourt.CourtName.Should().Be("Sân VIP");
        updatedCourt.SportType.Should().Be("Pickleball");
        (await courtService.GetCourtsAsync(venue.Id, ownerId)).Should().ContainSingle(c => c.Id == court.Id);
        (await courtService.DeleteCourtAsync(venue.Id, court.Id, ownerId)).Should().BeTrue();

        // PriceRules replace semantics
        await pricingService.UpsertPriceRulesAsync(venue.Id, ownerId, new List<UpsertPriceRuleDto>
        {
            new() { DayOfWeek = null, StartHour = "06:00", EndHour = "22:00", Price = 80000m, SportType = "Cầu lông" },
            new() { DayOfWeek = 0, StartHour = "17:00", EndHour = "21:00", Price = 120000m, SportType = "Cầu lông" }
        });
        await pricingService.UpsertPriceRulesAsync(venue.Id, ownerId, new List<UpsertPriceRuleDto>
        {
            new() { DayOfWeek = null, StartHour = "06:00", EndHour = "22:00", Price = 95000m, SportType = "Pickleball" }
        });
        var finalRules = (await pricingService.GetPriceRulesAsync(venue.Id, ownerId)).ToList();
        finalRules.Should().HaveCount(1);
        finalRules[0].Price.Should().Be(95000m);
    }

    [Fact]
    public async Task SportCategoryService_SupportsIntKeyCrudOperations()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var service = new SportCategoryService(uow);

        var created = await service.CreateAsync(new CreateSportCategoryDto
        {
            Name = "Bơi lội",
            Color = "#00AAFF",
            Icon = "🏊",
            Status = true
        });
        created.Id.Should().BeGreaterThan(0);

        var found = await service.GetByIdAsync(created.Id);
        found.Should().NotBeNull();
        found!.Name.Should().Be("Bơi lội");

        var updated = await service.UpdateAsync(created.Id, new CreateSportCategoryDto
        {
            Name = "Bơi lội Pro",
            Color = "#0088CC",
            Icon = "🏊",
            Status = false
        });
        updated.Should().BeTrue();
        (await service.GetByIdAsync(created.Id))!.Name.Should().Be("Bơi lội Pro");

        (await service.DeleteAsync(created.Id)).Should().BeTrue();
        (await service.GetByIdAsync(created.Id)).Should().BeNull();
    }
}
