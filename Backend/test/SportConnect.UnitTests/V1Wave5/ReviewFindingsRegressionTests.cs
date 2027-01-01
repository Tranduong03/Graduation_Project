using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Matches;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Recommendation;
using SportConnect.Application.Services.Scoring;
using SportConnect.Application.Services.Users;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.UnitTests.V1Wave5;

public class ReviewFindingsRegressionTests
{
    private static MyDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<MyDbContext>()
            .UseInMemoryDatabase($"ReviewFixes_{Guid.NewGuid()}")
            .Options;
        return new MyDbContext(options);
    }

    // Finding #1 (Critical): Clearing phone to empty then setting another phone must NOT bypass first-time auto-link
    [Fact]
    public async Task UserProfileService_CannotClearLinkedPhoneToBypassFirstTimeAutoLink()
    {
        await using var db = CreateDbContext();
        var user = new User { Id = Guid.NewGuid(), Username = "attacker", Email = "a@test.com", Phone = "0901111111" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var linker = new PhoneBookingLinker(uow);
        var service = new UserProfileService(uow, linker);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateUserProfileAsync(user.Id, new UpdateProfileDto { Phone = "" }));

        db.Users.Single(u => u.Id == user.Id).Phone.Should().Be("0901111111");
    }

    // Finding #2 (Critical): Creating walk-in booking with no BookerId and no CustomerPhone must leave BookerId = null
    [Fact]
    public async Task OwnerBookingService_CreateWalkInWithoutPhone_LeavesBookerIdNull()
    {
        await using var db = CreateDbContext();
        var owner = new User { Id = Guid.NewGuid(), Username = "owner", Email = "o@test.com" };
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Name = "Sân WalkIn",
            Address = "Addr",
            Status = VenueStatuses.Active,
            OperatingStartHour = TimeSpan.FromHours(6),
            OperatingEndHour = TimeSpan.FromHours(23)
        };
        var court = new Court { Id = Guid.NewGuid(), VenueId = venue.Id, CourtName = "Sân 1", SportType = "Cầu lông", Status = "AVAILABLE" };
        db.Users.Add(owner);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var service = new OwnerBookingService(uow, new PricingRuleSelector());
        var start = VietnamTime.Now.Date.AddDays(1).AddHours(10);

        var dto = await service.CreateOwnerBookingAsync(owner.Id, new CreateOwnerBookingDto
        {
            CourtId = court.Id,
            StartTime = start,
            EndTime = start.AddHours(1),
            CustomerName = "Khách lẻ không ghi SĐT",
            CustomerPhone = null
        });

        db.Bookings.Single(b => b.Id == dto.Id).BookerId.Should().BeNull();
    }

    // Finding #3 (Critical): State transitions & SUSPENDED guard on OwnerBookingService & OwnerOperationsService
    [Fact]
    public async Task OwnerBookingService_And_MonthlyContract_EnforceStatusTransitions_AndSuspendedGuard()
    {
        await using var db = CreateDbContext();
        var owner = new User { Id = Guid.NewGuid(), Username = "o3", Email = "o3@test.com" };
        var player = new User { Id = Guid.NewGuid(), Username = "p3", Email = "p3@test.com" };
        var venue = new Venue { Id = Guid.NewGuid(), OwnerId = owner.Id, Name = "V3", Address = "A", Status = VenueStatuses.Active };
        var court = new Court { Id = Guid.NewGuid(), VenueId = venue.Id, CourtName = "C1", SportType = "Cầu lông", Status = "AVAILABLE" };
        var voucher = new Voucher { Id = Guid.NewGuid(), VenueId = venue.Id, Code = "SALE10", UsedCount = 2 };
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = court.Id,
            BookerId = player.Id,
            Status = "PENDING",
            VoucherId = voucher.Id,
            StartTime = VietnamTime.Now.AddHours(4),
            EndTime = VietnamTime.Now.AddHours(5)
        };
        var completedBooking = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = court.Id,
            BookerId = player.Id,
            Status = "COMPLETED",
            StartTime = VietnamTime.Now.AddHours(-3),
            EndTime = VietnamTime.Now.AddHours(-2)
        };
        var suspendedPending = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = court.Id,
            BookerId = player.Id,
            Status = "PENDING",
            StartTime = VietnamTime.Now.AddHours(6),
            EndTime = VietnamTime.Now.AddHours(7)
        };
        var cancelledContract = new MonthlyContract
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            CourtId = court.Id,
            CustomerName = "Khách C",
            CustomerPhone = "0909888777",
            Status = "CANCELLED",
            StartDate = VietnamTime.Now.Date,
            EndDate = VietnamTime.Now.Date.AddDays(30),
            StartHour = TimeSpan.FromHours(18),
            EndHour = TimeSpan.FromHours(19)
        };

        db.Users.AddRange(owner, player);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Vouchers.Add(voucher);
        db.Bookings.AddRange(booking, completedBooking, suspendedPending);
        db.MonthlyContracts.Add(cancelledContract);
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var ownerBookingService = new OwnerBookingService(uow, new PricingRuleSelector());
        var opsService = new OwnerOperationsService(db);

        // First cancel succeeds and refunds voucher once (2 -> 1)
        (await ownerBookingService.UpdateBookingStatusAsync(booking.Id, owner.Id, "CANCELLED", "Mưa bão")).Should().BeTrue();
        db.Vouchers.Single(v => v.Id == voucher.Id).UsedCount.Should().Be(1);

        // Second cancel on already-CANCELLED booking must throw and NOT refund voucher again
        await Assert.ThrowsAsync<BadRequestException>(() =>
            ownerBookingService.UpdateBookingStatusAsync(booking.Id, owner.Id, "CANCELLED", "Hủy lại"));
        db.Vouchers.Single(v => v.Id == voucher.Id).UsedCount.Should().Be(1);

        // Resurrecting CANCELLED -> CONFIRMED must throw
        await Assert.ThrowsAsync<BadRequestException>(() =>
            ownerBookingService.UpdateBookingStatusAsync(booking.Id, owner.Id, "CONFIRMED"));

        // Cancelling COMPLETED booking must throw
        await Assert.ThrowsAsync<BadRequestException>(() =>
            ownerBookingService.UpdateBookingStatusAsync(completedBooking.Id, owner.Id, "CANCELLED", "Muốn hủy"));

        // Resurrecting CANCELLED monthly contract -> PAID must throw
        await Assert.ThrowsAsync<BadRequestException>(() =>
            opsService.UpdateMonthlyContractStatusAsync(venue.Id, cancelledContract.Id, owner.Id, "PAID"));

        // When venue is SUSPENDED, confirming PENDING booking must throw OwnerVenueSuspended
        venue.Status = VenueStatuses.Suspended;
        await db.SaveChangesAsync();

        var susEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            ownerBookingService.UpdateBookingStatusAsync(suspendedPending.Id, owner.Id, "CONFIRMED"));
        susEx.ErrorCode.Should().Be(ErrorCodes.OwnerVenueSuspended);
    }

    // Finding #4 (Critical): CourtBlockService uses transaction + AcquireAppLockAsync + checks active SlotHold
    [Fact]
    public async Task CourtBlockService_CreateBlock_AcquiresAppLockAndRejectsActiveSlotHold()
    {
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var venue = new Venue { Id = venueId, OwnerId = ownerId, Name = "V4", Status = VenueStatuses.Active };
        var court = new Court { Id = courtId, VenueId = venueId, CourtName = "C1" };

        var uowMock = new Mock<IUnitOfWork>();
        var venueRepo = new Mock<IGenericRepository<Venue>>();
        venueRepo.Setup(r => r.GetByIdAsync(venueId)).ReturnsAsync(venue);
        var courtReadRepo = new Mock<IReadRepository<Court>>();
        courtReadRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Court, bool>>>()))
            .ReturnsAsync([court]);
        var bookingReadRepo = new Mock<IReadRepository<Booking>>();
        bookingReadRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Booking, bool>>>()))
            .ReturnsAsync(Array.Empty<Booking>());
        var blockWriteRepo = new Mock<IWriteRepository<CourtBlock>>();

        uowMock.Setup(u => u.Repository<Venue>()).Returns(venueRepo.Object);
        uowMock.Setup(u => u.ReadRepository<Court>()).Returns(courtReadRepo.Object);
        uowMock.Setup(u => u.ReadRepository<Booking>()).Returns(bookingReadRepo.Object);
        uowMock.Setup(u => u.WriteRepository<CourtBlock>()).Returns(blockWriteRepo.Object);

        var start = VietnamTime.Now.AddHours(3);
        var end = start.AddHours(1);

        var holdStore = new Mock<ISlotHoldStore>();
        holdStore.Setup(s => s.IsHeldByAnotherUser(courtId, start, end, ownerId)).Returns(true);

        var service = new CourtBlockService(uowMock.Object, null, holdStore.Object);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateBlockAsync(venueId, ownerId, new CreateCourtBlockDto
            {
                CourtId = courtId,
                StartTime = start,
                EndTime = end,
                Reason = "Bảo trì"
            }));

        ex.ErrorCode.Should().Be(ErrorCodes.BookingSlotHeldByOther);
        uowMock.Verify(u => u.BeginTransactionAsync(), Times.Once);
        uowMock.Verify(u => u.AcquireAppLockAsync($"booking:court:{courtId}", It.IsAny<int>()), Times.Once);
        uowMock.Verify(u => u.RollbackTransactionAsync(), Times.Once);
    }

    // Finding #5 (Important): VenueReportService rejects booking belonging to a different venue than dto.VenueId
    [Fact]
    public async Task VenueReportService_RejectsBookingFromDifferentVenue()
    {
        await using var db = CreateDbContext();
        var reporter = new User { Id = Guid.NewGuid(), Username = "rep5", Email = "r5@test.com" };
        var venueA = new Venue { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Name = "Sân A", Address = "A", Status = VenueStatuses.Active };
        var venueB = new Venue { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Name = "Sân B", Address = "B", Status = VenueStatuses.Active };
        var courtB = new Court { Id = Guid.NewGuid(), VenueId = venueB.Id, CourtName = "C-B" };
        var bookingB = new Booking { Id = Guid.NewGuid(), CourtId = courtB.Id, BookerId = reporter.Id, Status = "CANCELLED" };

        db.Users.Add(reporter);
        db.Venues.AddRange(venueA, venueB);
        db.Courts.Add(courtB);
        db.Bookings.Add(bookingB);
        await db.SaveChangesAsync();

        var service = new VenueReportService(db);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateReportAsync(reporter.Id, new CreateVenueReportDto
            {
                VenueId = venueA.Id,
                BookingId = bookingB.Id,
                Category = ReportConstants.CategoryUnfairCancel,
                Description = "Vu khống sân A bằng đơn của sân B"
            }));
    }

    // Finding #6 (Important): AdminRepository.GetVenuesPagedAsync maps V1 suspension & review columns
    [Fact]
    public async Task AdminRepository_GetVenuesPagedAsync_MapsAllV1SuspensionAndReviewFields()
    {
        await using var db = CreateDbContext();
        var adminId = Guid.NewGuid();
        var owner = new User { Id = Guid.NewGuid(), Username = "o6", Email = "o6@test.com", FullName = "Owner 6" };
        var suspendedAt = DateTime.UtcNow.AddHours(-1);
        var reviewedAt = DateTime.UtcNow.AddDays(-5);
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            OwnerId = owner.Id,
            Name = "Sân Đình Chỉ",
            Address = "Addr",
            Status = VenueStatuses.Suspended,
            AllowOnlineBooking = false,
            SuspendReason = "Vi phạm nghiêm trọng",
            SuspendedAt = suspendedAt,
            ReviewedByAdminId = adminId,
            ReviewedAt = reviewedAt
        };
        db.Users.Add(owner);
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        var repo = new AdminRepository(db);
        var (items, total) = await repo.GetVenuesPagedAsync(null, VenueStatuses.Suspended, 1, 20);

        total.Should().Be(1);
        var item = items.Single();
        item.AllowOnlineBooking.Should().BeFalse();
        item.SuspendReason.Should().Be("Vi phạm nghiêm trọng");
        item.SuspendedAt.Should().Be(suspendedAt);
        item.ReviewedByAdminId.Should().Be(adminId);
        item.ReviewedAt.Should().Be(reviewedAt);
    }

    // Finding #7 (Important): CancelBooking & UpdateBookingStatus wrap cancel + match detach inside transaction
    [Fact]
    public async Task OwnerBookingService_CancelBooking_WrapsCancelAndMatchDetachInTransaction()
    {
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, CourtId = courtId, Status = "CONFIRMED", StartTime = VietnamTime.Now.AddHours(2), EndTime = VietnamTime.Now.AddHours(3) };
        var court = new Court { Id = courtId, VenueId = venueId, CourtName = "C1" };
        var venue = new Venue { Id = venueId, OwnerId = ownerId, Name = "V7", Status = VenueStatuses.Active };

        var uowMock = new Mock<IUnitOfWork>();
        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);
        var courtRepo = new Mock<IGenericRepository<Court>>();
        courtRepo.Setup(r => r.GetByIdAsync(courtId)).ReturnsAsync(court);
        var venueRepo = new Mock<IGenericRepository<Venue>>();
        venueRepo.Setup(r => r.GetByIdAsync(venueId)).ReturnsAsync(venue);
        var bookingWrite = new Mock<IWriteRepository<Booking>>();

        uowMock.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);
        uowMock.Setup(u => u.Repository<Court>()).Returns(courtRepo.Object);
        uowMock.Setup(u => u.Repository<Venue>()).Returns(venueRepo.Object);
        uowMock.Setup(u => u.WriteRepository<Booking>()).Returns(bookingWrite.Object);

        var syncMock = new Mock<IBookingCancellationSyncService>();
        syncMock.Setup(s => s.DetachMatchesForCancelledBookingsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), "Mất điện"))
            .ReturnsAsync(1);

        var service = new OwnerBookingService(uowMock.Object, new PricingRuleSelector(), null, null, null, syncMock.Object);

        var ok = await service.UpdateBookingStatusAsync(bookingId, ownerId, "CANCELLED", "Mất điện");
        ok.Should().BeTrue();
        uowMock.Verify(u => u.BeginTransactionAsync(), Times.Once);
        uowMock.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    // Finding #8 (Important): Unsafe URL schemes (javascript:, data:) rejected on ReceiptUrl & EvidenceUrls
    [Fact]
    public async Task BookingService_And_VenueReportService_RejectUnsafeUrlSchemes()
    {
        await using var db = CreateDbContext();
        var user = new User { Id = Guid.NewGuid(), Username = "u8", Email = "u8@test.com" };
        var venue = new Venue { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), Name = "V8", Address = "A", Status = VenueStatuses.Active };
        var court = new Court { Id = Guid.NewGuid(), VenueId = venue.Id, CourtName = "C1" };
        var holding = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = court.Id,
            BookerId = user.Id,
            Status = "HOLDING",
            HoldExpiresAt = DateTime.UtcNow.AddMinutes(5),
            StartTime = VietnamTime.Now.AddHours(2),
            EndTime = VietnamTime.Now.AddHours(3)
        };
        db.Users.Add(user);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Bookings.Add(holding);
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var reportService = new VenueReportService(db);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            bookingService.ConfirmBookingPaymentAsync(holding.Id, user.Id, new ConfirmBookingPaymentDto
            {
                ReceiptUrl = "javascript:alert(1)"
            }));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            reportService.CreateReportAsync(user.Id, new CreateVenueReportDto
            {
                VenueId = venue.Id,
                Category = ReportConstants.CategoryFraud,
                Description = "Test XSS",
                EvidenceUrls = ["data:text/html,<script>alert(1)</script>"]
            }));
    }

    // Finding #9 (Important): CompleteMatchAsync blocks future matches; ApproveJoinRequestAsync enforces OPEN + PENDING + capacity
    [Fact]
    public async Task MatchService_BlocksEarlyComplete_AndEnforcesApproveGuards()
    {
        await using var db = CreateDbContext();
        var host = new User { Id = Guid.NewGuid(), Username = "h9", Email = "h9@test.com" };
        var p1 = new User { Id = Guid.NewGuid(), Username = "p9a", Email = "p9a@test.com" };
        var p2 = new User { Id = Guid.NewGuid(), Username = "p9b", Email = "p9b@test.com" };
        var futureMatch = new MatchEntity
        {
            Id = Guid.NewGuid(),
            HostId = host.Id,
            Title = "Future Match",
            MaxPlayers = 2,
            Status = MatchStatuses.Open,
            CustomStartTime = VietnamTime.Now.AddHours(5),
            CustomEndTime = VietnamTime.Now.AddHours(7)
        };
        db.Users.AddRange(host, p1, p2);
        db.Matches.Add(futureMatch);
        db.MatchPlayers.AddRange(
            new MatchPlayer { MatchId = futureMatch.Id, UserId = p1.Id, Status = MatchStatuses.PlayerRejected },
            new MatchPlayer { MatchId = futureMatch.Id, UserId = p2.Id, Status = MatchStatuses.PlayerPending });
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var service = new MatchService(uow, new Mock<INotificationService>().Object, new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        // Cannot complete future match early to farm TrustScore
        var earlyEx = await Assert.ThrowsAsync<BadRequestException>(() => service.CompleteMatchAsync(futureMatch.Id, host.Id));
        earlyEx.ErrorCode.Should().Be(ErrorCodes.MatchCompleteTooEarly);

        // Cannot approve a REJECTED player
        await Assert.ThrowsAsync<BadRequestException>(() => service.ApproveJoinRequestAsync(futureMatch.Id, host.Id, p1.Id));

        // Approve p2 fills the match (MaxPlayers = 2 -> host + p2 = FULL)
        (await service.ApproveJoinRequestAsync(futureMatch.Id, host.Id, p2.Id)).Should().BeTrue();
        db.Matches.Single(m => m.Id == futureMatch.Id).Status.Should().Be(MatchStatuses.Full);

        // Attempting to approve another pending player when FULL must throw
        var p3 = new User { Id = Guid.NewGuid(), Username = "p9c", Email = "p9c@test.com" };
        db.Users.Add(p3);
        db.MatchPlayers.Add(new MatchPlayer { MatchId = futureMatch.Id, UserId = p3.Id, Status = MatchStatuses.PlayerPending });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() => service.ApproveJoinRequestAsync(futureMatch.Id, host.Id, p3.Id));
    }

    // Finding #10 (Important): RecommendationService excludes already-joined match even when ShowPlayerCount == false
    [Fact]
    public async Task RecommendationService_ExcludesAlreadyJoinedHiddenPlayerCountMatch()
    {
        await using var db = CreateDbContext();
        var host = new User { Id = Guid.NewGuid(), Username = "h10", Email = "h10@test.com" };
        var viewer = new User { Id = Guid.NewGuid(), Username = "v10", Email = "v10@test.com" };
        var hiddenMatch = new MatchEntity
        {
            Id = Guid.NewGuid(),
            HostId = host.Id,
            Title = "Hidden Count Match",
            MaxPlayers = 8,
            ShowPlayerCount = false,
            Status = MatchStatuses.Open,
            CustomStartTime = VietnamTime.Now.AddHours(3),
            CustomEndTime = VietnamTime.Now.AddHours(5)
        };
        db.Users.AddRange(host, viewer);
        db.Matches.Add(hiddenMatch);
        db.MatchPlayers.Add(new MatchPlayer
        {
            MatchId = hiddenMatch.Id,
            UserId = viewer.Id,
            Status = MatchStatuses.PlayerApproved
        });
        await db.SaveChangesAsync();

        var uow = new UnitOfWork(db);
        var matchService = new MatchService(uow, new Mock<INotificationService>().Object, new MatchGuestService(uow), NullLogger<MatchService>.Instance);
        var recService = new RecommendationService(
            uow,
            matchService,
            Array.Empty<IMatchScoringRule>(),
            Array.Empty<ITeamScoringRule>());

        var recs = (await recService.GetMatchRecommendationsAsync(viewer.Id)).ToList();
        recs.Should().NotContain(r => r.Match.Id == hiddenMatch.Id);
    }

    // Live QA Agent 1 Bug: ApiResponse<int> (GET /api/notifications/unread-count) threw 500 in System.Text.Json
    [Fact]
    public void ApiResponse_WithValueTypeInt_SerializesCleanlyIncludingZero()
    {
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var zeroJson = JsonSerializer.Serialize(ApiResponse<int>.Ok(0), opts);
        var fiveJson = JsonSerializer.Serialize(ApiResponse<int>.Ok(5), opts);

        zeroJson.Should().Contain("\"isSuccess\":true").And.Contain("\"data\":0");
        fiveJson.Should().Contain("\"isSuccess\":true").And.Contain("\"data\":5");
    }
}
