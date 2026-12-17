using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Matches;

namespace SportConnect.UnitTests.Wave3;

public class MatchServiceRefactoredTests
{
    [Fact]
    public void MatchStatuses_HelpersClassifyParticipantCancelAndAttendanceStatusesCorrectly()
    {
        MatchStatuses.IsActiveParticipant(MatchStatuses.PlayerApproved).Should().BeTrue();
        MatchStatuses.IsActiveParticipant(MatchStatuses.PlayerAttended).Should().BeTrue();
        MatchStatuses.IsActiveParticipant(MatchStatuses.PlayerNoShow).Should().BeTrue();
        MatchStatuses.IsActiveParticipant(MatchStatuses.PlayerPending).Should().BeFalse();
        MatchStatuses.IsActiveParticipant(MatchStatuses.PlayerRejected).Should().BeFalse();

        MatchStatuses.ShouldNotifyOnMatchCancel(MatchStatuses.PlayerApproved).Should().BeTrue();
        MatchStatuses.ShouldNotifyOnMatchCancel(MatchStatuses.PlayerPending).Should().BeTrue();
        MatchStatuses.ShouldNotifyOnMatchCancel(MatchStatuses.PlayerAttended).Should().BeTrue();
        MatchStatuses.ShouldNotifyOnMatchCancel(MatchStatuses.PlayerRejected).Should().BeFalse();
        MatchStatuses.ShouldNotifyOnMatchCancel(MatchStatuses.PlayerNoShow).Should().BeFalse();

        MatchStatuses.IsValidAttendanceStatus(MatchStatuses.PlayerAttended).Should().BeTrue();
        MatchStatuses.IsValidAttendanceStatus(MatchStatuses.PlayerNoShow).Should().BeTrue();
        MatchStatuses.IsValidAttendanceStatus(MatchStatuses.PlayerApproved).Should().BeTrue();
        MatchStatuses.IsValidAttendanceStatus(MatchStatuses.PlayerPending).Should().BeFalse();

        MatchStatuses.IsGuestEmail("guest_123@sportconnect.guest").Should().BeTrue();
        MatchStatuses.IsGuestEmail("user@gmail.com").Should().BeFalse();
        MatchStatuses.IsGuestEmail(null).Should().BeFalse();
    }

    [Fact]
    public async Task CancelMatchAsync_NotifiesEligibleRealPlayersBeforeMarkingRejected_AndSkipsGuestsAndRejected()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var approvedId = Guid.NewGuid();
        var pendingId = Guid.NewGuid();
        var attendedId = Guid.NewGuid();
        var rejectedId = Guid.NewGuid();
        var noShowId = Guid.NewGuid();
        var guestId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "host@t.com" },
            new User { Id = approvedId, Username = "p1", Email = "p1@t.com" },
            new User { Id = pendingId, Username = "p2", Email = "p2@t.com" },
            new User { Id = attendedId, Username = "p3", Email = "p3@t.com" },
            new User { Id = rejectedId, Username = "p4", Email = "p4@t.com" },
            new User { Id = noShowId, Username = "p5", Email = "p5@t.com" },
            new User { Id = guestId, Username = "guest_x", Email = "guest_x@sportconnect.guest" });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        var guestService = new MatchGuestService(uow);
        var service = new MatchService(uow, notifMock.Object, guestService, NullLogger<MatchService>.Instance);

        var match = await service.CreateMatchAsync(hostId, new CreateMatchDto { Title = "Hủy Kèo", MaxPlayers = 10 });
        db.MatchPlayers.AddRange(
            new MatchPlayer { MatchId = match.Id, UserId = approvedId, Status = MatchStatuses.PlayerApproved },
            new MatchPlayer { MatchId = match.Id, UserId = pendingId, Status = MatchStatuses.PlayerPending },
            new MatchPlayer { MatchId = match.Id, UserId = attendedId, Status = MatchStatuses.PlayerAttended },
            new MatchPlayer { MatchId = match.Id, UserId = rejectedId, Status = MatchStatuses.PlayerRejected },
            new MatchPlayer { MatchId = match.Id, UserId = noShowId, Status = MatchStatuses.PlayerNoShow },
            new MatchPlayer { MatchId = match.Id, UserId = guestId, Status = MatchStatuses.PlayerApproved });
        await db.SaveChangesAsync();

        var ok = await service.CancelMatchAsync(match.Id, hostId);
        ok.Should().BeTrue();

        var reloaded = await service.GetMatchByIdAsync(match.Id);
        reloaded!.Status.Should().Be(MatchStatuses.Cancelled);
        reloaded.Players.Should().OnlyContain(p => p.Status == MatchStatuses.PlayerRejected);

        // Eligible real players MUST receive cancellation notification
        notifMock.Verify(n => n.CreateNotificationAsync(approvedId, "Kèo đấu bị HỦY ⚠️", It.Is<string>(s => s.Contains("Hủy Kèo"))), Times.Once);
        notifMock.Verify(n => n.CreateNotificationAsync(pendingId, "Kèo đấu bị HỦY ⚠️", It.Is<string>(s => s.Contains("Hủy Kèo"))), Times.Once);
        notifMock.Verify(n => n.CreateNotificationAsync(attendedId, "Kèo đấu bị HỦY ⚠️", It.Is<string>(s => s.Contains("Hủy Kèo"))), Times.Once);

        // Previously REJECTED, NO_SHOW, and synthetic @sportconnect.guest users must NOT be notified
        notifMock.Verify(n => n.CreateNotificationAsync(rejectedId, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        notifMock.Verify(n => n.CreateNotificationAsync(noShowId, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        notifMock.Verify(n => n.CreateNotificationAsync(guestId, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task MatchLifecycle_DelegatesExternalPlayerAndSwallowsNotificationExceptionsWithLogging()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var p1Id = Guid.NewGuid();
        var p2Id = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "h@t.com", FullName = "Host" },
            new User { Id = p1Id, Username = "p1", Email = "p1@t.com", FullName = "Player 1" },
            new User { Id = p2Id, Username = "p2", Email = "p2@t.com", FullName = "Player 2" });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        notifMock.Setup(n => n.CreateNotificationAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("SignalR failed"));

        var guestServiceMock = new Mock<IMatchGuestService>();
        var expectedGuest = new MatchPlayerDto { UserId = Guid.NewGuid(), UserName = "Guest Delegate", IsGuest = true, Status = MatchStatuses.PlayerApproved };
        guestServiceMock.Setup(g => g.AddExternalPlayerAsync(It.IsAny<Guid>(), hostId, "Guest Delegate"))
            .ReturnsAsync(expectedGuest);

        var loggerMock = new Mock<ILogger<MatchService>>();

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, notifMock.Object, guestServiceMock.Object, loggerMock.Object);

        var created = await service.CreateMatchAsync(hostId, new CreateMatchDto { Title = "Lifecycle", MaxPlayers = 2 });
        (await service.JoinMatchAsync(created.Id, p1Id)).Should().BeTrue();
        (await service.ApproveJoinRequestAsync(created.Id, hostId, p1Id)).Should().BeTrue();

        (await service.GetMatchByIdAsync(created.Id))!.Status.Should().Be(MatchStatuses.Full);

        (await service.LeaveMatchAsync(created.Id, p1Id)).Should().BeTrue();
        (await service.GetMatchByIdAsync(created.Id))!.Status.Should().Be(MatchStatuses.Open);

        (await service.JoinMatchAsync(created.Id, p2Id)).Should().BeTrue();
        (await service.RejectJoinRequestAsync(created.Id, hostId, p2Id)).Should().BeTrue();

        // Verify TryNotifyAsync swallowed notification exception and logged errors without breaking workflow
        loggerMock.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(5));

        // Verify AddExternalPlayerAsync delegates cleanly to IMatchGuestService
        var guestResult = await service.AddExternalPlayerAsync(created.Id, hostId, "Guest Delegate");
        guestResult.Should().BeSameAs(expectedGuest);
        guestServiceMock.Verify(g => g.AddExternalPlayerAsync(created.Id, hostId, "Guest Delegate"), Times.Once);

        // Verify attendance validation edge cases
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateAttendanceAsync(created.Id, hostId, p2Id, MatchStatuses.PlayerAttended)))
            .ErrorCode.Should().Be(ErrorCodes.MatchOnlyApprovedCheckIn);
    }

    [Fact]
    public void ServiceCollection_ResolvesMatchServiceAndMatchGuestServiceTogether()
    {
        var services = new ServiceCollection();
        services.AddScoped<IUnitOfWork>(_ => Mock.Of<IUnitOfWork>());
        services.AddScoped<INotificationService>(_ => Mock.Of<INotificationService>());
        services.AddScoped<IMatchGuestService, MatchGuestService>();
        services.AddScoped<ILogger<MatchService>>(_ => NullLogger<MatchService>.Instance);
        services.AddScoped<IMatchService, MatchService>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IMatchGuestService>().Should().BeOfType<MatchGuestService>();
        scope.ServiceProvider.GetRequiredService<IMatchService>().Should().BeOfType<MatchService>();
    }

    [Fact]
    public async Task MatchService_CoversGuardErrors_AttendancePaths_PendingLeaveOnFull_AndCancelNotifyResilience()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var activePlayerId = Guid.NewGuid();
        var pendingPlayerId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var secondApprovedId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "h@t.com" },
            new User { Id = activePlayerId, Username = "p1", Email = "p1@t.com" },
            new User { Id = pendingPlayerId, Username = "p2", Email = "p2@t.com" },
            new User { Id = secondApprovedId, Username = "p3", Email = "p3@t.com" });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        var callIndex = 0;
        notifMock.Setup(n => n.CreateNotificationAsync(It.IsAny<Guid>(), "Kèo đấu bị HỦY ⚠️", It.IsAny<string>()))
            .Callback(() =>
            {
                if (Interlocked.Increment(ref callIndex) == 1)
                {
                    throw new InvalidOperationException("First notification failed");
                }
            })
            .Returns(Task.CompletedTask);

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, notifMock.Object, new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        var fullMatch = await service.CreateMatchAsync(hostId, new CreateMatchDto { Title = "Edge Match", MaxPlayers = 2 });
        await service.JoinMatchAsync(fullMatch.Id, pendingPlayerId);
        await service.JoinMatchAsync(fullMatch.Id, activePlayerId);

        // Duplicate join fails
        (await Assert.ThrowsAsync<BadRequestException>(() => service.JoinMatchAsync(fullMatch.Id, activePlayerId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchAlreadyApplied);

        // Approve activePlayer transitions match to FULL
        await service.ApproveJoinRequestAsync(fullMatch.Id, hostId, activePlayerId);
        (await service.GetMatchByIdAsync(fullMatch.Id))!.Status.Should().Be(MatchStatuses.Full);

        // New player cannot join FULL match
        (await Assert.ThrowsAsync<BadRequestException>(() => service.JoinMatchAsync(fullMatch.Id, outsiderId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchNotOpen);

        // PENDING player leaving FULL match must NOT reopen it to OPEN
        (await service.LeaveMatchAsync(fullMatch.Id, pendingPlayerId)).Should().BeTrue();
        (await service.GetMatchByIdAsync(fullMatch.Id))!.Status.Should().Be(MatchStatuses.Full);

        // Leave guards: host cannot leave; non-member 404
        (await Assert.ThrowsAsync<BadRequestException>(() => service.LeaveMatchAsync(fullMatch.Id, hostId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchHostCannotLeave);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.LeaveMatchAsync(fullMatch.Id, outsiderId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchPlayerNotMember);

        // Approve/Reject guards
        (await Assert.ThrowsAsync<ForbiddenException>(() => service.ApproveJoinRequestAsync(fullMatch.Id, outsiderId, activePlayerId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchUnauthorized);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.RejectJoinRequestAsync(fullMatch.Id, hostId, outsiderId)))
            .ErrorCode.Should().Be(ErrorCodes.MatchRequestNotFound);

        // UpdateAttendance: NO_SHOW -> APPROVED -> guard errors
        (await service.UpdateAttendanceAsync(fullMatch.Id, hostId, activePlayerId, MatchStatuses.PlayerNoShow)).Should().BeTrue();
        (await service.UpdateAttendanceAsync(fullMatch.Id, hostId, activePlayerId, MatchStatuses.PlayerApproved)).Should().BeTrue();
        (await Assert.ThrowsAsync<BadRequestException>(() => service.UpdateAttendanceAsync(fullMatch.Id, hostId, activePlayerId, "INVALID")))
            .ErrorCode.Should().Be(ErrorCodes.MatchInvalidAttendanceStatus);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAttendanceAsync(fullMatch.Id, hostId, outsiderId, MatchStatuses.PlayerAttended)))
            .ErrorCode.Should().Be(ErrorCodes.MatchPlayerNotFound);
        (await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdateAttendanceAsync(fullMatch.Id, outsiderId, activePlayerId, MatchStatuses.PlayerAttended)))
            .ErrorCode.Should().Be(ErrorCodes.MatchUnauthorized);

        // CancelMatch resilience: 1st notify fails, 2nd eligible player STILL notified
        db.MatchPlayers.Add(new MatchPlayer { MatchId = fullMatch.Id, UserId = secondApprovedId, Status = MatchStatuses.PlayerApproved });
        await db.SaveChangesAsync();

        (await service.CancelMatchAsync(fullMatch.Id, hostId)).Should().BeTrue();
        notifMock.Verify(n => n.CreateNotificationAsync(It.IsAny<Guid>(), "Kèo đấu bị HỦY ⚠️", It.IsAny<string>()), Times.Exactly(2));
    }
}
