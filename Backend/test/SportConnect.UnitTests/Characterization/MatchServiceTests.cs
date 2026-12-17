using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Matches;

namespace SportConnect.UnitTests.Characterization;

public class MatchServiceTests
{
    private static MatchService CreateMatchService(UnitOfWork uow, INotificationService? notificationService = null) =>
        new(
            uow,
            notificationService ?? Mock.Of<INotificationService>(),
            new MatchGuestService(uow),
            NullLogger<MatchService>.Instance);

    [Fact]
    public async Task CreateMatchAsync_And_GetAllMatchesAsync_FilterAndMapCorrectly()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        db.Users.Add(new User { Id = ownerId, Username = "host", Email = "host@test.com", FullName = "Host A" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "Sân A", Address = "Addr A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        db.Bookings.Add(new Booking { Id = bookingId, BookerId = ownerId, CourtId = courtId, Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = CreateMatchService(uow);

        Func<Task> forbiddenCall = () => service.CreateMatchAsync(otherId, new CreateMatchDto { BookingId = bookingId, Title = "T", MaxPlayers = 4 });
        (await forbiddenCall.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var created = await service.CreateMatchAsync(ownerId, new CreateMatchDto { BookingId = bookingId, Title = "Kèo tối", MaxPlayers = 4 });
        created.Status.Should().Be("OPEN");
        created.VenueName.Should().Be("Sân A");
        created.HostName.Should().Be("Host A");

        Func<Task> duplicateCall = () => service.CreateMatchAsync(ownerId, new CreateMatchDto { BookingId = bookingId, Title = "Dup", MaxPlayers = 4 });
        await duplicateCall.Should().ThrowAsync<AppException>();

        var openMatches = (await service.GetAllMatchesAsync("OPEN")).ToList();
        openMatches.Should().ContainSingle(m => m.Id == created.Id);
        (await service.GetAllMatchesAsync("CANCELLED")).Should().BeEmpty();
    }

    [Fact]
    public async Task JoinApproveRejectAttendanceLeaveAndExternalPlayer_ManageLifecycleAndNotifications()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        var rejectedPlayerId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "h@test.com" },
            new User { Id = playerId, Username = "p1", Email = "p1@test.com" },
            new User { Id = rejectedPlayerId, Username = "p2", Email = "p2@test.com" });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        var service = CreateMatchService(uow, notifMock.Object);

        var match = await service.CreateMatchAsync(hostId, new CreateMatchDto
        {
            Title = "3-player match",
            MaxPlayers = 3,
            CustomVenueName = "External"
        });

        await service.JoinMatchAsync(match.Id, playerId);
        await service.ApproveJoinRequestAsync(match.Id, hostId, playerId);

        await service.JoinMatchAsync(match.Id, rejectedPlayerId);
        await service.RejectJoinRequestAsync(match.Id, hostId, rejectedPlayerId);

        await service.UpdateAttendanceAsync(match.Id, hostId, playerId, "ATTENDED");
        var attendedMatch = await service.GetMatchByIdAsync(match.Id);
        attendedMatch!.Players.Should().ContainSingle(p => p.UserId == playerId && p.Status == "ATTENDED");
        attendedMatch.Players.Should().ContainSingle(p => p.UserId == rejectedPlayerId && p.Status == "REJECTED");

        var guestDto = await service.AddExternalPlayerAsync(match.Id, hostId, "Khách mời A");
        guestDto.IsGuest.Should().BeTrue();
        (await service.GetMatchByIdAsync(match.Id))!.Status.Should().Be("FULL");

        await service.LeaveMatchAsync(match.Id, playerId);
        (await service.GetMatchByIdAsync(match.Id))!.Status.Should().Be("OPEN");

        notifMock.Verify(n => n.CreateNotificationAsync(hostId, It.IsAny<string>(), It.IsAny<string>()), Times.AtLeastOnce);
        notifMock.Verify(n => n.CreateNotificationAsync(playerId, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        notifMock.Verify(n => n.CreateNotificationAsync(rejectedPlayerId, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task CancelMatchAsync_CancelsMatchAndMarksPlayersRejected()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "h@test.com" },
            new User { Id = playerId, Username = "p1", Email = "p1@test.com" });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = CreateMatchService(uow);
        var match = await service.CreateMatchAsync(hostId, new CreateMatchDto { Title = "Cancel Test", MaxPlayers = 4 });
        await service.JoinMatchAsync(match.Id, playerId);
        await service.ApproveJoinRequestAsync(match.Id, hostId, playerId);

        var ok = await service.CancelMatchAsync(match.Id, hostId);
        ok.Should().BeTrue();

        var cancelled = await service.GetMatchByIdAsync(match.Id);
        cancelled!.Status.Should().Be("CANCELLED");
        cancelled.Players.Should().ContainSingle(p => p.UserId == playerId && p.Status == "REJECTED");
    }
}
