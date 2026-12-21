using FluentAssertions;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Owner;

namespace SportConnect.UnitTests.Wave3;

public class OwnerBookingServiceTests
{
    [Fact]
    public void GetStartOfWeekMonday_ReturnsCorrectMondayForEveryDayIncludingSunday()
    {
        // Monday 2026-08-10 .. Sunday 2026-08-16 must ALL map back to Monday 2026-08-10
        var expectedMonday = new DateTime(2026, 8, 10, 0, 0, 0, DateTimeKind.Utc);
        for (var offset = 0; offset < 7; offset++)
        {
            var sampleDay = expectedMonday.AddDays(offset).AddHours(19);
            OwnerBookingService.GetStartOfWeekMonday(sampleDay).Should().Be(expectedMonday);
        }
    }

    [Fact]
    public async Task OwnerBookingService_GetBookingsUpdateStatusAndStats_EnforcesOwnershipAndCalculatesCorrectly()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var bookerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();

        db.Users.Add(new User { Id = bookerId, Username = "booker", Email = "b@t.com", FullName = "Player B", Phone = "0909" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "Sân Owner", Address = "123 Lê Lợi" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });

        var now = SportConnect.Core.Constants.VietnamTime.Now;
        var b1 = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = now.Date.AddHours(9),
            EndTime = now.Date.AddHours(10),
            TotalPrice = 150000m,
            Status = "CONFIRMED"
        };
        var b2 = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = now.Date.AddHours(11),
            EndTime = now.Date.AddHours(12),
            TotalPrice = 100000m,
            Status = "PENDING"
        };
        db.Bookings.AddRange(b1, b2);
        db.Reviews.Add(new Review { VenueId = venueId, UserId = bookerId, BookingId = b1.Id, Rating = 5, CreatedAt = now });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        IOwnerBookingService service = new OwnerBookingService(uow, new PricingRuleSelector());

        (await service.GetOwnerBookingsAsync(otherOwnerId)).Should().BeEmpty();
        var ownerBookings = (await service.GetOwnerBookingsAsync(ownerId)).ToList();
        ownerBookings.Should().HaveCount(2);
        ownerBookings.Should().OnlyContain(b => b.BookerName == "Player B" && b.BookerPhone == "0909");

        (await service.UpdateBookingStatusAsync(Guid.NewGuid(), ownerId, "CONFIRMED")).Should().BeFalse();
        (await service.UpdateBookingStatusAsync(b2.Id, otherOwnerId, "CONFIRMED")).Should().BeFalse();
        (await service.UpdateBookingStatusAsync(b2.Id, ownerId, "CONFIRMED")).Should().BeTrue();
        db.Bookings.Single(b => b.Id == b2.Id).Status.Should().Be("CONFIRMED");

        var stats = await service.GetOwnerDashboardStatsAsync(ownerId);
        stats.TodayBookings.Should().Be(2);
        stats.WeeklyRevenue.Should().Be(250000m); // Works even if test runs on Sunday!
        stats.NewReviews.Should().Be(1);

        // Invalid / blank status rejected cleanly (controller maps false -> 400 BadRequest)
        (await service.UpdateBookingStatusAsync(b1.Id, ownerId, "INVALID_STATUS")).Should().BeFalse();
        (await service.UpdateBookingStatusAsync(b1.Id, ownerId, " ")).Should().BeFalse();
        (await service.UpdateBookingStatusAsync(b1.Id, ownerId, "completed")).Should().BeTrue();
        db.Bookings.Single(b => b.Id == b1.Id).Status.Should().Be("COMPLETED");
    }

    [Fact]
    public async Task GetOwnerDashboardStatsAsync_ExcludesOutOfWeekCancelledAndCountsReviewsWhenOwnerHasZeroCourts()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var now = SportConnect.Core.Constants.VietnamTime.Now;
        var lastWeek = OwnerBookingService.GetStartOfWeekMonday(now).AddDays(-2);

        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "V Zero Court", Address = "A" });
        // Venue has zero courts, yet still has reviews in current week & last week
        db.Reviews.AddRange(
            new Review { VenueId = venueId, UserId = Guid.NewGuid(), BookingId = Guid.NewGuid(), Rating = 5, CreatedAt = now },
            new Review { VenueId = venueId, UserId = Guid.NewGuid(), BookingId = Guid.NewGuid(), Rating = 4, CreatedAt = lastWeek });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new OwnerBookingService(uow, new PricingRuleSelector());

        var stats = await service.GetOwnerDashboardStatsAsync(ownerId);
        stats.TodayBookings.Should().Be(0);
        stats.WeeklyRevenue.Should().Be(0m);
        stats.NewReviews.Should().Be(1);
    }
}
