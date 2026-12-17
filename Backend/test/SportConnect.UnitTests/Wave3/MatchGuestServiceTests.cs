using FluentAssertions;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using MatchEntity = SportConnect.Core.Entities.Match;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Matches;

namespace SportConnect.UnitTests.Wave3;

public class MatchGuestServiceTests
{
    [Fact]
    public async Task AddExternalPlayerAsync_CreatesGuestUserMarksFullAndEnforcesGuards()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var match = new MatchEntity { HostId = hostId, Title = "Guest Match", MaxPlayers = 3, Status = MatchStatuses.Open };
        var cancelledMatch = new MatchEntity { HostId = hostId, Title = "Cancelled", MaxPlayers = 4, Status = MatchStatuses.Cancelled };
        db.Users.Add(new User { Id = hostId, Username = "host", Email = "host@t.com" });
        db.Matches.AddRange(match, cancelledMatch);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        IMatchGuestService guestService = new MatchGuestService(uow);

        // First guest: 1 (host) + 1 = 2 < 3 -> stays OPEN
        var guest1 = await guestService.AddExternalPlayerAsync(match.Id, hostId, "Khách 1");
        guest1.UserName.Should().Be("Khách 1");
        guest1.Status.Should().Be(MatchStatuses.PlayerApproved);
        guest1.IsGuest.Should().BeTrue();
        db.Matches.Single(m => m.Id == match.Id).Status.Should().Be(MatchStatuses.Open);

        // Verify persisted guest user email matches GuestEmailDomain
        var guestUser = db.Users.Single(u => u.Id == guest1.UserId);
        MatchStatuses.IsGuestEmail(guestUser.Email).Should().BeTrue();

        // Second guest: 1 (host) + 2 = 3 >= MaxPlayers -> transitions match to FULL
        var guest2 = await guestService.AddExternalPlayerAsync(match.Id, hostId, "Khách 2");
        guest2.IsGuest.Should().BeTrue();
        db.Matches.Single(m => m.Id == match.Id).Status.Should().Be(MatchStatuses.Full);

        // Adding beyond capacity throws MatchAlreadyFull
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            guestService.AddExternalPlayerAsync(match.Id, hostId, "Khách 3")))
            .ErrorCode.Should().Be(ErrorCodes.MatchAlreadyFull);

        // Missing match, non-host, cancelled match
        (await Assert.ThrowsAsync<NotFoundException>(() =>
            guestService.AddExternalPlayerAsync(Guid.NewGuid(), hostId, "X")))
            .ErrorCode.Should().Be(ErrorCodes.MatchNotFound);

        (await Assert.ThrowsAsync<ForbiddenException>(() =>
            guestService.AddExternalPlayerAsync(match.Id, otherId, "X")))
            .ErrorCode.Should().Be(ErrorCodes.MatchUnauthorized);

        (await Assert.ThrowsAsync<BadRequestException>(() =>
            guestService.AddExternalPlayerAsync(cancelledMatch.Id, hostId, "X")))
            .ErrorCode.Should().Be(ErrorCodes.MatchCancelled);
    }

    [Fact]
    public async Task AddExternalPlayerAsync_CommitsAtomicallyInSingleCompleteCall_AndHandlesEdgeCases()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var regularPlayerId = Guid.NewGuid();
        var matchOneSlot = new MatchEntity { HostId = hostId, Title = "Max1", MaxPlayers = 1, Status = MatchStatuses.Open };
        var matchMixed = new MatchEntity { HostId = hostId, Title = "Mixed", MaxPlayers = 3, Status = MatchStatuses.Open };
        db.Matches.AddRange(matchOneSlot, matchMixed);
        db.MatchPlayers.Add(new MatchPlayer { MatchId = matchMixed.Id, UserId = regularPlayerId, Status = MatchStatuses.PlayerAttended });
        await db.SaveChangesAsync();

        using var innerUow = new UnitOfWork(db);
        var uowMock = new Moq.Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<MatchEntity>()).Returns(() => innerUow.Repository<MatchEntity>());
        uowMock.Setup(u => u.ReadRepository<MatchPlayer>()).Returns(() => innerUow.ReadRepository<MatchPlayer>());
        uowMock.Setup(u => u.WriteRepository<User>()).Returns(() => innerUow.WriteRepository<User>());
        uowMock.Setup(u => u.WriteRepository<MatchPlayer>()).Returns(() => innerUow.WriteRepository<MatchPlayer>());
        uowMock.Setup(u => u.WriteRepository<MatchEntity>()).Returns(() => innerUow.WriteRepository<MatchEntity>());
        uowMock.Setup(u => u.CompleteAsync()).Returns(() => innerUow.CompleteAsync());

        var guestService = new MatchGuestService(uowMock.Object);

        // MaxPlayers <= 1 (host alone already fills slot)
        (await Assert.ThrowsAsync<BadRequestException>(() =>
            guestService.AddExternalPlayerAsync(matchOneSlot.Id, hostId, "X")))
            .ErrorCode.Should().Be(ErrorCodes.MatchAlreadyFull);

        // Existing ATTENDED player + null playerName guest transitions to FULL in ONE atomic CompleteAsync call
        var dto = await guestService.AddExternalPlayerAsync(matchMixed.Id, hostId, null!);
        dto.UserName.Should().BeEmpty();
        db.Matches.Single(m => m.Id == matchMixed.Id).Status.Should().Be(MatchStatuses.Full);
        uowMock.Verify(u => u.CompleteAsync(), Moq.Times.Once);
    }
}
