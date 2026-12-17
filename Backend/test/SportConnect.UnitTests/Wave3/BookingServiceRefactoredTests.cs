using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.UnitTests.Wave3;

public class BookingServiceRefactoredTests
{
    [Fact]
    public async Task GetAvailabilityAsync_WorksWithMockRepositoryReturningNullCourtNavigation()
    {
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var targetDate = new DateTime(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc);

        var venue = new Venue
        {
            Id = venueId,
            OwnerId = Guid.NewGuid(),
            Name = "Sân Mock",
            Address = "Addr",
            OperatingStartHour = TimeSpan.FromHours(8),
            OperatingEndHour = TimeSpan.FromHours(9).Add(TimeSpan.FromMinutes(15))
        };
        var court = new Court { Id = courtId, VenueId = venueId, CourtName = "Sân 1", SportType = "Cầu lông", Status = "AVAILABLE" };
        var rule = new PriceRule { VenueId = venueId, DayOfWeek = null, StartHour = TimeSpan.FromHours(8), EndHour = TimeSpan.FromHours(10), Price = 100000m };

        // Critical L2(a) assertion: Booking.Court is intentionally null! Old b.Court.VenueId would throw NullReferenceException.
        var bookingWithNullNav = new Booking
        {
            CourtId = courtId,
            Court = null!,
            StartTime = targetDate.AddHours(8),
            EndTime = targetDate.AddHours(8).AddMinutes(30),
            Status = "CONFIRMED"
        };

        var venueRepo = new Mock<IReadRepository<Venue>>();
        venueRepo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Venue, bool>>>())).ReturnsAsync(new[] { venue });

        var courtRepo = new Mock<IReadRepository<Court>>();
        courtRepo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Court, bool>>>())).ReturnsAsync(new[] { court });

        var priceRepo = new Mock<IReadRepository<PriceRule>>();
        priceRepo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<PriceRule, bool>>>())).ReturnsAsync(new[] { rule });

        var bookingRepo = new Mock<IReadRepository<Booking>>();
        bookingRepo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Booking, bool>>>()))
            .Returns((Expression<Func<Booking, bool>> predicate) =>
            {
                var compiled = predicate.Compile();
                return Task.FromResult<IEnumerable<Booking>>(new[] { bookingWithNullNav }.Where(compiled).ToList());
            });

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.ReadRepository<Venue>()).Returns(venueRepo.Object);
        uowMock.Setup(u => u.ReadRepository<Court>()).Returns(courtRepo.Object);
        uowMock.Setup(u => u.ReadRepository<PriceRule>()).Returns(priceRepo.Object);
        uowMock.Setup(u => u.ReadRepository<Booking>()).Returns(bookingRepo.Object);

        IBookingService service = new BookingService(uowMock.Object, new PricingRuleSelector());
        var availability = await service.GetAvailabilityAsync(venueId, targetDate);

        availability.Should().ContainSingle();
        availability[0].TimeSlots.Should().HaveCount(3);
        availability[0].TimeSlots[0].IsAvailable.Should().BeFalse(); // Matched via courtIds without touching b.Court
        availability[0].TimeSlots[1].IsAvailable.Should().BeTrue();
        availability[0].TimeSlots[2].Price.Should().Be(25000m); // 15-min odd block
    }

    [Fact]
    public async Task BookingService_CreateBookingAndGetMyBookings_UsePricingSelectorAndHandleValidationGuards()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A", OperatingStartHour = TimeSpan.FromHours(6), OperatingEndHour = TimeSpan.FromHours(22) });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1", Status = "AVAILABLE" });
        db.PriceRules.Add(new PriceRule { VenueId = venueId, DayOfWeek = null, StartHour = TimeSpan.FromHours(6), EndHour = TimeSpan.FromHours(22), Price = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());

        var future = DateTime.UtcNow.Date.AddDays(2).AddHours(10);
        var created = await service.CreateBookingAsync(userId, new CreateBookingDto { CourtId = courtId, StartTime = future, EndTime = future.AddHours(1).AddMinutes(30) });
        created.TotalPrice.Should().Be(150000m);

        (await service.GetMyBookingsAsync(userId)).Should().ContainSingle(b => b.Id == created.Id);
        (await service.GetMyBookingsAsync(Guid.NewGuid())).Should().BeEmpty();

        (await Assert.ThrowsAsync<BadRequestException>(() => service.CreateBookingAsync(userId, new CreateBookingDto { CourtId = courtId, StartTime = future.AddHours(2), EndTime = future.AddHours(1) })))
            .ErrorCode.Should().Be(ErrorCodes.BookingInvalidTimeRange);
        (await Assert.ThrowsAsync<BadRequestException>(() => service.CreateBookingAsync(userId, new CreateBookingDto { CourtId = courtId, StartTime = DateTime.UtcNow.AddHours(-2), EndTime = DateTime.UtcNow.AddHours(-1) })))
            .ErrorCode.Should().Be(ErrorCodes.BookingPastTime);
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateBookingAsync(userId, null!));
    }

    [Fact]
    public async Task BookingDtoMapper_And_AvailabilityEdgeCases_HandleMidnightOverlapCancelledMaintenanceAndFallbacks()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var venueId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var courtActiveId = Guid.NewGuid();
        var courtMaintId = Guid.NewGuid();
        var bookerId = Guid.NewGuid();
        var targetDate = DateTime.UtcNow.Date.AddDays(5);

        db.Users.Add(new User { Id = bookerId, Username = "u_fallback", Email = "u@t.com", FullName = null, Phone = null });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "Sân Đêm", Address = "Addr", OperatingStartHour = TimeSpan.Zero, OperatingEndHour = TimeSpan.FromHours(2) });
        db.Courts.AddRange(
            new Court { Id = courtActiveId, VenueId = venueId, CourtName = "C Active", Status = "AVAILABLE" },
            new Court { Id = courtMaintId, VenueId = venueId, CourtName = "C Maint", Status = "MAINTENANCE" });

        // Booking from prev day 23:00 -> targetDate 01:00 must block 00:00..01:00; CANCELLED booking must NOT block 01:00..02:00
        var midnightBooking = new Booking { BookerId = bookerId, CourtId = courtActiveId, StartTime = targetDate.AddHours(-1), EndTime = targetDate.AddHours(1), Status = "CONFIRMED", TotalPrice = 100000m };
        var cancelledBooking = new Booking { BookerId = bookerId, CourtId = courtActiveId, StartTime = targetDate.AddHours(1), EndTime = targetDate.AddHours(2), Status = "CANCELLED", TotalPrice = 50000m };
        var orphanBooking = new Booking { BookerId = bookerId, CourtId = Guid.NewGuid(), StartTime = targetDate.AddHours(3), EndTime = targetDate.AddHours(4), Status = "PENDING", TotalPrice = 50000m };
        db.Bookings.AddRange(midnightBooking, cancelledBooking, orphanBooking);
        db.Matches.Add(new SportConnect.Core.Entities.Match { BookingId = midnightBooking.Id, HostId = bookerId, Title = "Match 1", MaxPlayers = 4 });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());

        var availability = await service.GetAvailabilityAsync(venueId, targetDate);
        availability.Should().ContainSingle(c => c.CourtId == courtActiveId);
        availability[0].TimeSlots[0].IsAvailable.Should().BeFalse(); // 00:00-00:30 blocked by prev-night booking
        availability[0].TimeSlots[1].IsAvailable.Should().BeFalse(); // 00:30-01:00 blocked
        availability[0].TimeSlots[2].IsAvailable.Should().BeTrue();  // 01:00-01:30 CANCELLED does not block

        // Re-booking over CANCELLED slot succeeds
        var rebooked = await service.CreateBookingAsync(bookerId, new CreateBookingDto { CourtId = courtActiveId, StartTime = targetDate.AddHours(1), EndTime = targetDate.AddHours(2) });
        rebooked.Should().NotBeNull();

        // Direct BookingDtoMapper verification
        var mappedOwnerView = await BookingDtoMapper.MapToDtosAsync(uow, new[] { midnightBooking, orphanBooking }, includeBookerDetails: true);
        mappedOwnerView[0].HasMatch.Should().BeTrue();
        mappedOwnerView[0].BookerName.Should().Be("u_fallback");
        mappedOwnerView[0].BookerPhone.Should().BeEmpty();
        mappedOwnerView[1].VenueName.Should().Be("N/A");
        mappedOwnerView[1].CourtName.Should().Be("N/A");
        (await BookingDtoMapper.MapToDtosAsync(uow, Array.Empty<Booking>())).Should().BeEmpty();
    }
}
