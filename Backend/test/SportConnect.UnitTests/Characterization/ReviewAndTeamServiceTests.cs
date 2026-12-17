using FluentAssertions;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Team;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Services.Public;
using SportConnect.Application.Services.Teams;

namespace SportConnect.UnitTests.Characterization;

public class ReviewAndTeamServiceTests
{
    [Fact]
    public async Task ReviewService_ValidatesConfirmedOwnBooking_AndUpdatesVenueAverageRating()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var confirmedBookingId = Guid.NewGuid();
        var pendingBookingId = Guid.NewGuid();

        db.Users.Add(new User { Id = userId, Username = "reviewer", Email = "r@test.com", FullName = "Reviewer" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "Sân Review", Address = "Q3" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        db.Bookings.AddRange(
            new Booking { Id = confirmedBookingId, BookerId = userId, CourtId = courtId, Status = "CONFIRMED", TotalPrice = 100000m },
            new Booking { Id = pendingBookingId, BookerId = userId, CourtId = courtId, Status = "PENDING", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new ReviewService(uow);

        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateReviewAsync(userId, new CreateReviewDto { BookingId = pendingBookingId, Rating = 5 }));
        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateReviewAsync(userId, new CreateReviewDto { BookingId = confirmedBookingId, Rating = 6 }));

        var review = await service.CreateReviewAsync(userId, new CreateReviewDto { BookingId = confirmedBookingId, Rating = 4, Comment = "Tốt" });
        review.Rating.Should().Be(4);
        db.Venues.Single(v => v.Id == venueId).ReviewCount.Should().Be(1);
        db.Venues.Single(v => v.Id == venueId).AverageRating.Should().Be(4.0);

        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateReviewAsync(userId, new CreateReviewDto { BookingId = confirmedBookingId, Rating = 5 }));
    }

    [Fact]
    public async Task TeamService_ManagesTeamCreationJoinApprovalRejectionAndLeave()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var captainId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = captainId, Username = "cap", Email = "cap@test.com", FullName = "Cap" },
            new User { Id = memberId, Username = "mem", Email = "mem@test.com", FullName = "Mem" });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new TeamService(uow);

        var team = await service.CreateTeamAsync(captainId, new CreateTeamDto { Name = "FC Test", SportType = "Bóng đá", SkillLevel = "INTERMEDIATE" });
        team.MemberCount.Should().Be(1);

        await service.JoinTeamAsync(team.Id, memberId);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.ApproveMemberAsync(team.Id, memberId, memberId));

        await service.ApproveMemberAsync(team.Id, captainId, memberId);
        (await service.GetTeamByIdAsync(team.Id))!.MemberCount.Should().Be(2);

        await Assert.ThrowsAsync<BadRequestException>(() => service.LeaveTeamAsync(team.Id, captainId));
        (await service.LeaveTeamAsync(team.Id, memberId)).Should().BeTrue();
        (await service.GetTeamByIdAsync(team.Id))!.MemberCount.Should().Be(1);
    }
}
