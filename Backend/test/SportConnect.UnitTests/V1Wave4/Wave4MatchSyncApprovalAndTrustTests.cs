using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Matches;
using SportConnect.Application.Services.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.V1Wave4;

public class Wave4MatchSyncApprovalAndTrustTests
{
    [Fact]
    public async Task OwnerCancelsBooking_DetachesLinkedMatchToExternalVenue_KeepsPlayers_AndNotifiesHostAndPlayers()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var owner = new User { Username = "owner_m", Email = "om@test.com", FullName = "Chủ Sân" };
        var host = new User { Username = "host_m", Email = "hm@test.com", FullName = "Host A" };
        var player = new User { Username = "player_m", Email = "pm@test.com", FullName = "Player B" };
        var venue = new Venue { OwnerId = owner.Id, Name = "Sân Cầu Lông Thủ Đức", Address = "Thủ Đức", Status = VenueStatuses.Active };
        var court = new Court { VenueId = venue.Id, CourtName = "Sân 2", SportType = "Cầu lông" };

        var start = VietnamTime.Now.Date.AddDays(2).AddHours(19);
        var end = start.AddHours(2);
        var booking = new Booking
        {
            BookerId = host.Id,
            CourtId = court.Id,
            StartTime = start,
            EndTime = end,
            TotalPrice = 200000m,
            Status = "CONFIRMED"
        };
        var match = new SportConnect.Core.Entities.Match
        {
            BookingId = booking.Id,
            HostId = host.Id,
            Title = "Kèo tối thứ 4",
            MaxPlayers = 8,
            FeePerPlayer = 50000m,
            Status = MatchStatuses.Open
        };
        var mp = new MatchPlayer { MatchId = match.Id, UserId = player.Id, Status = MatchStatuses.PlayerApproved };

        db.Users.AddRange(owner, host, player);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Bookings.Add(booking);
        db.Matches.Add(match);
        db.MatchPlayers.Add(mp);
        await db.SaveChangesAsync();

        var notifyMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        IBookingCancellationSyncService syncService = new BookingCancellationSyncService(uow, notifyMock.Object);
        var ownerBookingService = new OwnerBookingService(
            uow,
            new PricingRuleSelector(),
            notificationService: notifyMock.Object,
            cancellationSyncService: syncService);

        (await ownerBookingService.UpdateBookingStatusAsync(booking.Id, owner.Id, "CANCELLED", "Mất điện toàn khu vực")).Should().BeTrue();

        var updatedMatch = db.Matches.Single(m => m.Id == match.Id);
        updatedMatch.BookingId.Should().BeNull();
        updatedMatch.Status.Should().Be(MatchStatuses.Open);
        updatedMatch.CustomVenueName.Should().Be("Sân Cầu Lông Thủ Đức");
        updatedMatch.CustomCourtName.Should().Be("Sân 2");
        updatedMatch.CustomStartTime.Should().Be(start);
        updatedMatch.CustomEndTime.Should().Be(end);
        updatedMatch.DetachedFromBookingReason.Should().Be("Mất điện toàn khu vực");
        db.MatchPlayers.Single(x => x.MatchId == match.Id && x.UserId == player.Id).Status.Should().Be(MatchStatuses.PlayerApproved);

        notifyMock.Verify(n => n.CreateNotificationAsync(host.Id, It.IsAny<string>(), It.Is<string>(s => s.Contains("sân ngoài"))), Times.Once);
        notifyMock.Verify(n => n.CreateNotificationAsync(player.Id, It.IsAny<string>(), It.Is<string>(s => s.Contains("Kèo tối thứ 4"))), Times.Once);
    }

    [Fact]
    public async Task MatchDtoMapper_HidesPlayerCountAndRosterForNonHost_WhenShowPlayerCountIsFalse()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var host = new User { Username = "host_hide", Email = "hh@test.com", FullName = "Host Hide" };
        var p1 = new User { Username = "p1_hide", Email = "p1h@test.com", FullName = "Player 1" };
        var viewer = new User { Username = "viewer_hide", Email = "vh@test.com", FullName = "Viewer" };
        var match = new SportConnect.Core.Entities.Match
        {
            HostId = host.Id,
            Title = "Kèo ẩn số lượng",
            MaxPlayers = 16,
            ShowPlayerCount = false,
            Status = MatchStatuses.Open,
            CustomVenueName = "Sân ngoài"
        };
        db.Users.AddRange(host, p1, viewer);
        db.Matches.Add(match);
        db.MatchPlayers.Add(new MatchPlayer { MatchId = match.Id, UserId = p1.Id, Status = MatchStatuses.PlayerApproved });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, new Mock<INotificationService>().Object, new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        var viewerView = await service.GetMatchByIdAsync(match.Id, viewer.Id, isAdmin: false);
        viewerView!.IsPlayerCountHidden.Should().BeTrue();
        viewerView.CurrentPlayers.Should().Be(0);
        viewerView.MaxPlayers.Should().Be(0);
        viewerView.IsFull.Should().BeFalse();
        viewerView.Players.Should().BeEmpty();

        var hostView = await service.GetMatchByIdAsync(match.Id, host.Id, isAdmin: false);
        hostView!.IsPlayerCountHidden.Should().BeFalse();
        hostView.CurrentPlayers.Should().Be(2);
        hostView.MaxPlayers.Should().Be(16);
        hostView.Players.Should().HaveCount(1);
    }

    [Fact]
    public async Task JoinMatch_SupportsAutoAll_AndAutoCriteriaChecklistWithSevenLevelScaleAndFallback()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var host = new User { Username = "host_auto", Email = "ha@test.com", FullName = "Host Auto" };
        var qualified = new User
        {
            Username = "qual_u",
            Email = "q@test.com",
            FullName = "Qualified",
            Gender = "MALE",
            SportsLevel = "TB Khá",
            ExperienceMonths = 12,
            TrustScore = 95,
            CompletedMatchesCount = 5
        };
        var underQualified = new User
        {
            Username = "under_u",
            Email = "u@test.com",
            FullName = "UnderQualified",
            Gender = "MALE",
            SportsLevel = "YẾU",
            ExperienceMonths = 2,
            TrustScore = 70,
            CompletedMatchesCount = 0
        };
        db.Users.AddRange(host, qualified, underQualified);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var evaluator = new MatchAutoApprovalEvaluator();
        var service = new MatchService(
            uow,
            new Mock<INotificationService>().Object,
            new MatchGuestService(uow),
            NullLogger<MatchService>.Instance,
            evaluator);

        // 1. AUTO_ALL match
        var autoAllMatch = await service.CreateMatchAsync(host.Id, new CreateMatchDto
        {
            Title = "Kèo tự duyệt tất cả",
            MaxPlayers = 6,
            FeePerPlayer = 50000m,
            CustomVenueName = "Sân A",
            ApprovalMode = MatchApprovalModes.AutoAll
        });
        await service.JoinMatchAsync(autoAllMatch.Id, underQualified.Id);
        db.MatchPlayers.Single(mp => mp.MatchId == autoAllMatch.Id && mp.UserId == underQualified.Id)
            .Status.Should().Be(MatchStatuses.PlayerApproved);

        // 2. AUTO_CRITERIA with fallbackToManual = true
        var criteriaMatch = await service.CreateMatchAsync(host.Id, new CreateMatchDto
        {
            Title = "Kèo duyệt theo tiêu chí",
            MaxPlayers = 8,
            FeePerPlayer = 60000m,
            CustomVenueName = "Sân B",
            MaleSkillLevels = "TB+, TB Khá, Khá",
            ApprovalMode = MatchApprovalModes.AutoCriteria,
            ApprovalCriteria = new MatchApprovalCriteriaDto
            {
                RequireSkillMatch = true,
                MinExperienceMonths = 6,
                MinTrustScore = 85,
                MinCompletedMatches = 2,
                FallbackToManual = true
            }
        });

        await service.JoinMatchAsync(criteriaMatch.Id, qualified.Id);
        var qEntry = db.MatchPlayers.Single(mp => mp.MatchId == criteriaMatch.Id && mp.UserId == qualified.Id);
        qEntry.Status.Should().Be(MatchStatuses.PlayerApproved);

        await service.JoinMatchAsync(criteriaMatch.Id, underQualified.Id);
        var uEntry = db.MatchPlayers.Single(mp => mp.MatchId == criteriaMatch.Id && mp.UserId == underQualified.Id);
        uEntry.Status.Should().Be(MatchStatuses.PlayerPending);
        uEntry.AutoApprovalNotes.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CompleteMatchAsync_AppliesTrustScoreAndCompletedCountsOnce_AndLocksFurtherAttendanceEdits()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var host = new User { Username = "host_t", Email = "ht@test.com", TrustScore = 100, CompletedMatchesCount = 0 };
        var pAttended = new User { Username = "pa_t", Email = "pat@test.com", TrustScore = 90, CompletedMatchesCount = 1, NoShowCount = 0 };
        var pNoShow = new User { Username = "pn_t", Email = "pnt@test.com", TrustScore = 100, CompletedMatchesCount = 0, NoShowCount = 0 };
        var match = new SportConnect.Core.Entities.Match
        {
            HostId = host.Id,
            Title = "Kèo test điểm uy tín",
            MaxPlayers = 6,
            Status = MatchStatuses.Open,
            CustomStartTime = VietnamTime.Now.AddHours(-2),
            CustomEndTime = VietnamTime.Now.AddHours(-1)
        };
        db.Users.AddRange(host, pAttended, pNoShow);
        db.Matches.Add(match);
        db.MatchPlayers.AddRange(
            new MatchPlayer { MatchId = match.Id, UserId = pAttended.Id, Status = MatchStatuses.PlayerApproved },
            new MatchPlayer { MatchId = match.Id, UserId = pNoShow.Id, Status = MatchStatuses.PlayerApproved });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, new Mock<INotificationService>().Object, new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        // Host marks NO_SHOW before completion (can toggle freely without mutating TrustScore yet)
        await service.UpdateAttendanceAsync(match.Id, host.Id, pNoShow.Id, MatchStatuses.PlayerNoShow);
        db.Users.Single(u => u.Id == pNoShow.Id).TrustScore.Should().Be(100);

        // Complete match -> applies scores once; APPROVED auto-becomes ATTENDED; host +1 match
        await service.CompleteMatchAsync(match.Id, host.Id);

        var savedAttended = db.Users.Single(u => u.Id == pAttended.Id);
        savedAttended.TrustScore.Should().Be(92);
        savedAttended.CompletedMatchesCount.Should().Be(2);

        var savedNoShow = db.Users.Single(u => u.Id == pNoShow.Id);
        savedNoShow.TrustScore.Should().Be(90);
        savedNoShow.NoShowCount.Should().Be(1);

        db.Users.Single(u => u.Id == host.Id).CompletedMatchesCount.Should().Be(1);

        // Further attendance edits after COMPLETED are blocked
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateAttendanceAsync(match.Id, host.Id, pNoShow.Id, MatchStatuses.PlayerAttended));
        ex.ErrorCode.Should().Be(ErrorCodes.MatchAttendanceNotAllowed);
    }
}
