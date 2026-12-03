using FluentAssertions;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Services;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.Characterization;

public class BookingServiceTests
{
    [Fact]
    public async Task GetAvailabilityAsync_AppliesPrecedenceAndCapsOddClosingSlot()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var targetDate = DateTime.UtcNow.Date.AddDays(2);

        db.Venues.Add(new Venue
        {
            Id = venueId,
            OwnerId = Guid.NewGuid(),
            Name = "Sân Test",
            Address = "123 Test",
            OperatingStartHour = new TimeSpan(16, 0, 0),
            OperatingEndHour = new TimeSpan(18, 15, 0), // Ends at :15 -> odd 15-min last slot
            Status = "ACTIVE"
        });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "Sân 1", SportType = "Cầu lông", Status = "AVAILABLE" });

        // Narrow all-day rule (17:00-18:00) vs wide day-specific rule (16:00-19:00): day-specific must win for 16:00-19:00
        db.PriceRules.AddRange(
            new PriceRule { VenueId = venueId, DayOfWeek = null, StartHour = new TimeSpan(17, 0, 0), EndHour = new TimeSpan(18, 0, 0), Price = 100000m },
            new PriceRule { VenueId = venueId, DayOfWeek = (int)targetDate.DayOfWeek, StartHour = new TimeSpan(16, 0, 0), EndHour = new TimeSpan(19, 0, 0), Price = 120000m }
        );
        db.Bookings.Add(new Booking
        {
            BookerId = Guid.NewGuid(),
            CourtId = courtId,
            StartTime = targetDate.AddHours(16),
            EndTime = targetDate.AddHours(16).AddMinutes(30),
            TotalPrice = 60000m,
            Status = "CONFIRMED"
        });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow);

        var availability = await service.GetAvailabilityAsync(venueId, targetDate);

        availability.Should().HaveCount(1);
        var slots = availability[0].TimeSlots;
        slots.Should().HaveCount(5); // 16:00-16:30, 16:30-17:00, 17:00-17:30, 17:30-18:00, 18:00-18:15
        slots[0].IsAvailable.Should().BeFalse();
        slots[0].Price.Should().Be(60000m); // 120k * 0.5h
        slots[2].Price.Should().Be(60000m); // Day-specific rule wins over narrow null-day rule
        slots[4].EndTime.Should().Be(targetDate.AddHours(18).AddMinutes(15));
        slots[4].Price.Should().Be(30000m); // 120k * 0.25h
    }

    [Fact]
    public async Task CreateBookingAsync_CalculatesPriceAndPreventsOverlap()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date.AddDays(3).AddHours(10);
        var end = start.AddHours(1);

        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A", OperatingStartHour = TimeSpan.FromHours(6), OperatingEndHour = TimeSpan.FromHours(22) });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1", Status = "AVAILABLE" });
        db.PriceRules.Add(new PriceRule { VenueId = venueId, DayOfWeek = null, StartHour = TimeSpan.FromHours(6), EndHour = TimeSpan.FromHours(22), Price = 120000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow);

        var dto = await service.CreateBookingAsync(userId, new CreateBookingDto
        {
            CourtId = courtId,
            StartTime = start,
            EndTime = end
        });

        dto.TotalPrice.Should().Be(120000m);
        dto.Status.Should().Be("PENDING");

        Func<Task> overlapCall = () => service.CreateBookingAsync(userId, new CreateBookingDto
        {
            CourtId = courtId,
            StartTime = start.AddMinutes(30),
            EndTime = end.AddMinutes(30)
        });
        await overlapCall.Should().ThrowAsync<BadRequestException>();

        (await service.GetMyBookingsAsync(userId)).Should().ContainSingle(b => b.Id == dto.Id);
    }

    [Fact]
    public async Task UpdateBookingStatusAsync_EnforcesOwnerAuthorization()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookerId = Guid.NewGuid();

        db.Users.Add(new User { Id = bookerId, Username = "booker", Email = "b@test.com", FullName = "Booker" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "V", Address = "A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        var booking = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = DateTime.UtcNow.Date.AddHours(10),
            EndTime = DateTime.UtcNow.Date.AddHours(11),
            TotalPrice = 200000m,
            Status = "PENDING"
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow);

        (await service.UpdateBookingStatusAsync(booking.Id, Guid.NewGuid(), "CONFIRMED")).Should().BeFalse();
        (await service.UpdateBookingStatusAsync(booking.Id, ownerId, "CONFIRMED")).Should().BeTrue();
        (await service.GetOwnerBookingsAsync(ownerId)).Should().ContainSingle(b => b.BookerName == "Booker");
    }

    [Fact]
    public async Task GetOwnerDashboardStatsAsync_MatchesCurrentWeekCalculation()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "V", Address = "A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        var booking = new Booking
        {
            BookerId = Guid.NewGuid(),
            CourtId = courtId,
            StartTime = now.Date.AddHours(10),
            EndTime = now.Date.AddHours(11),
            TotalPrice = 200000m,
            Status = "CONFIRMED"
        };
        db.Bookings.Add(booking);
        db.Reviews.Add(new Review { VenueId = venueId, UserId = Guid.NewGuid(), BookingId = booking.Id, Rating = 5, CreatedAt = now });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow);

        var stats = await service.GetOwnerDashboardStatsAsync(ownerId);
        stats.TodayBookings.Should().Be(1);

        // Current BookingService.cs:324 uses -(int)now.DayOfWeek + (int)DayOfWeek.Monday, which shifts startOfWeek to tomorrow on Sundays.
        if (now.DayOfWeek != DayOfWeek.Sunday)
        {
            stats.WeeklyRevenue.Should().Be(200000m);
            stats.NewReviews.Should().Be(1);
        }
        else
        {
            stats.WeeklyRevenue.Should().Be(0m);
            stats.NewReviews.Should().Be(0);
        }
    }
}
