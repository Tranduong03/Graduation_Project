using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Admin;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Infrastructure.Services;

namespace SportConnect.UnitTests.V1Wave5;

public class Wave5AdminReportsAndSuspensionTests
{
    private static MyDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<MyDbContext>()
            .UseInMemoryDatabase($"Wave5Db_{Guid.NewGuid()}")
            .Options;
        return new MyDbContext(options);
    }

    [Fact]
    public async Task ApproveOwnerAsync_RecordsReviewedByAdminIdAndTimestamp_OnProfileAndVenue()
    {
        var adminId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var profile = new OwnerProfile { UserId = userId, VerificationStatus = "Pending", OnboardingStatus = "Completed" };
        var venue = new Venue { Id = venueId, OwnerId = userId, Name = "Sân A", Address = "Addr", Status = VenueStatuses.PendingApproval };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(userId)).ReturnsAsync(profile);
        repo.Setup(r => r.GetRoleByNameAsync(AppRoles.Owner)).ReturnsAsync(new Role { Id = Guid.NewGuid(), RoleName = AppRoles.Owner });
        repo.Setup(r => r.UserHasRoleAsync(userId, It.IsAny<Guid>())).ReturnsAsync(true);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(userId, VenueStatuses.PendingApproval)).ReturnsAsync(venue);
        repo.Setup(r => r.HasVenueImagesAsync(venueId)).ReturnsAsync(true);

        var notifier = new Mock<INotificationService>();
        var service = new AdminService(repo.Object, notifier.Object);

        var ok = await service.ApproveOwnerAsync(userId, adminId);

        ok.Should().BeTrue();
        profile.ReviewedByAdminId.Should().Be(adminId);
        profile.ReviewedAt.Should().NotBeNull();
        venue.ReviewedByAdminId.Should().Be(adminId);
        venue.ReviewedAt.Should().NotBeNull();
        notifier.Verify(n => n.CreateNotificationAsync(
            userId,
            It.IsAny<string>(),
            It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task UpdateVenueStatusAsync_Suspend_RequiresReason_KeepsBookingsUnchanged_AndNotifiesCustomersAndOwner()
    {
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var customer1 = Guid.NewGuid();
        var customer2 = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var venue = new Venue
        {
            Id = venueId,
            OwnerId = ownerId,
            Name = "Sân Gian Lận",
            Address = "123 ABC",
            Status = VenueStatuses.Active,
            AllowOnlineBooking = true
        };

        var booking1 = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = Guid.NewGuid(),
            BookerId = customer1,
            Status = "CONFIRMED",
            StartTime = VietnamTime.Now.AddHours(3),
            EndTime = VietnamTime.Now.AddHours(4)
        };
        var booking2 = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = Guid.NewGuid(),
            BookerId = customer2,
            Status = "PENDING",
            StartTime = VietnamTime.Now.AddHours(5),
            EndTime = VietnamTime.Now.AddHours(6)
        };
        var walkInBooking = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = Guid.NewGuid(),
            BookerId = null,
            CustomerPhone = "0909123456",
            Status = "CONFIRMED",
            StartTime = VietnamTime.Now.AddHours(7),
            EndTime = VietnamTime.Now.AddHours(8)
        };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetVenueByIdAsync(venueId)).ReturnsAsync(venue);
        repo.Setup(r => r.GetUpcomingActiveBookingsForVenueAsync(venueId, It.IsAny<DateTime>()))
            .ReturnsAsync([booking1, booking2, walkInBooking]);

        var notifier = new Mock<INotificationService>();
        var service = new AdminService(repo.Object, notifier.Object);

        // Missing reason -> AdminSuspendReasonRequired
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateVenueStatusAsync(venueId, adminId, new UpdateVenueStatusDto
            {
                Status = VenueStatuses.Suspended,
                Reason = "   "
            }));
        ex.ErrorCode.Should().Be(ErrorCodes.AdminSuspendReasonRequired);

        // Valid suspend
        var result = await service.UpdateVenueStatusAsync(venueId, adminId, new UpdateVenueStatusDto
        {
            Status = VenueStatuses.Suspended,
            Reason = "Hủy đơn vô cớ nhiều lần"
        });

        result.Status.Should().Be(VenueStatuses.Suspended);
        result.AllowOnlineBooking.Should().BeFalse();
        result.AffectedUpcomingBookingsCount.Should().Be(3);

        venue.Status.Should().Be(VenueStatuses.Suspended);
        venue.AllowOnlineBooking.Should().BeFalse();
        venue.SuspendReason.Should().Be("Hủy đơn vô cớ nhiều lần");
        venue.SuspendedByAdminId.Should().Be(adminId);
        venue.SuspendedAt.Should().NotBeNull();

        // User decision #3: keep booking statuses unchanged!
        booking1.Status.Should().Be("CONFIRMED");
        booking2.Status.Should().Be("PENDING");
        walkInBooking.Status.Should().Be("CONFIRMED");

        // Notify affected registered customers + owner
        notifier.Verify(n => n.CreateNotificationAsync(customer1, It.IsAny<string>(), It.Is<string>(m => m.Contains("Hủy đơn vô cớ nhiều lần"))), Times.Once);
        notifier.Verify(n => n.CreateNotificationAsync(customer2, It.IsAny<string>(), It.Is<string>(m => m.Contains("Hủy đơn vô cớ nhiều lần"))), Times.Once);
        notifier.Verify(n => n.CreateNotificationAsync(ownerId, It.IsAny<string>(), It.Is<string>(m => m.Contains("Hủy đơn vô cớ nhiều lần"))), Times.Once);
    }

    [Fact]
    public async Task UpdateVenueStatusAsync_Unsuspend_RestoresActive_ClearsReason_AndKeepsAllowOnlineBookingFalse()
    {
        var adminId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var venue = new Venue
        {
            Id = venueId,
            OwnerId = ownerId,
            Name = "Sân Phục Hồi",
            Status = VenueStatuses.Suspended,
            AllowOnlineBooking = false,
            SuspendReason = "Vi phạm cũ",
            SuspendedAt = DateTime.UtcNow.AddDays(-2),
            SuspendedByAdminId = Guid.NewGuid()
        };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetVenueByIdAsync(venueId)).ReturnsAsync(venue);

        var notifier = new Mock<INotificationService>();
        var service = new AdminService(repo.Object, notifier.Object);

        var result = await service.UpdateVenueStatusAsync(venueId, adminId, new UpdateVenueStatusDto
        {
            Status = VenueStatuses.Active
        });

        result.Status.Should().Be(VenueStatuses.Active);
        result.AllowOnlineBooking.Should().BeFalse();
        venue.Status.Should().Be(VenueStatuses.Active);
        venue.AllowOnlineBooking.Should().BeFalse();
        venue.SuspendReason.Should().BeNull();
        venue.SuspendedAt.Should().BeNull();
        venue.SuspendedByAdminId.Should().BeNull();
        notifier.Verify(n => n.CreateNotificationAsync(ownerId, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task VenueReportService_CreateReport_EnforcesUnfairCancelBookingAndDuplicateGuard_AndAdminCanResolve()
    {
        await using var db = CreateDbContext();
        var owner = new User { Id = Guid.NewGuid(), Username = "owner1", Email = "o@test.com", FullName = "Owner 1" };
        var reporter = new User { Id = Guid.NewGuid(), Username = "player1", Email = "p@test.com", FullName = "Player 1" };
        var adminId = Guid.NewGuid();
        var venue = new Venue { Id = Guid.NewGuid(), OwnerId = owner.Id, Name = "Sân Test", Address = "Addr", Status = VenueStatuses.Active };
        var court = new Court { Id = Guid.NewGuid(), VenueId = venue.Id, CourtName = "Sân 1", SportType = "Cầu lông", Status = "AVAILABLE" };
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CourtId = court.Id,
            BookerId = reporter.Id,
            Status = "CANCELLED",
            CancelReason = "Chủ sân hủy",
            StartTime = VietnamTime.Now.AddHours(2),
            EndTime = VietnamTime.Now.AddHours(3)
        };

        db.Users.AddRange(owner, reporter);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var notifier = new Mock<INotificationService>();
        var service = new VenueReportService(db, notifier.Object);

        // 1. UNFAIR_CANCEL without BookingId -> ReportBookingRequired
        var missingBookingEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateReportAsync(reporter.Id, new CreateVenueReportDto
            {
                VenueId = venue.Id,
                Category = ReportConstants.CategoryUnfairCancel,
                Description = "Hủy kèo vô cớ"
            }));
        missingBookingEx.ErrorCode.Should().Be(ErrorCodes.ReportBookingRequired);

        // 2. Valid UNFAIR_CANCEL report with BookingId + evidence
        var created = await service.CreateReportAsync(reporter.Id, new CreateVenueReportDto
        {
            VenueId = venue.Id,
            BookingId = booking.Id,
            Category = ReportConstants.CategoryUnfairCancel,
            Description = "Chủ sân hủy đơn sau khi đã chuyển khoản",
            EvidenceUrls = ["https://cdn.example/proof1.jpg"]
        });

        created.Status.Should().Be(ReportConstants.StatusOpen);
        created.VenueId.Should().Be(venue.Id);
        created.EvidenceUrls.Should().ContainSingle().Which.Should().Be("https://cdn.example/proof1.jpg");

        // 3. Duplicate OPEN report for same venue + booking -> ReportDuplicateOpen
        var dupEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateReportAsync(reporter.Id, new CreateVenueReportDto
            {
                VenueId = venue.Id,
                BookingId = booking.Id,
                Category = ReportConstants.CategoryUnfairCancel,
                Description = "Spam lại"
            }));
        dupEx.ErrorCode.Should().Be(ErrorCodes.ReportDuplicateOpen);

        // 4. General platform feedback (VenueId == null) succeeds cleanly
        var feedback = await service.CreateReportAsync(reporter.Id, new CreateVenueReportDto
        {
            Category = ReportConstants.CategoryGeneralFeedback,
            Description = "Đề xuất thêm lọc sân theo bãi giữ xe"
        });
        feedback.VenueId.Should().BeNull();
        feedback.Category.Should().Be(ReportConstants.CategoryGeneralFeedback);

        // 5. My reports returns both
        var myReports = await service.GetMyReportsAsync(reporter.Id);
        myReports.Should().HaveCount(2);

        // 6. Admin paged query filters by category
        var (pagedItems, total) = await service.GetReportsPagedAsync(ReportConstants.StatusOpen, ReportConstants.CategoryUnfairCancel, null, 1, 20);
        total.Should().Be(1);
        pagedItems.Should().ContainSingle(r => r.Id == created.Id);

        // 7. Admin resolves report and notifies reporter
        var resolved = await service.ResolveReportAsync(created.Id, adminId, new ResolveVenueReportDto
        {
            Status = ReportConstants.StatusResolved,
            AdminNote = "Đã kiểm tra và đình chỉ sân vi phạm."
        });

        resolved.Status.Should().Be(ReportConstants.StatusResolved);
        resolved.AdminNote.Should().Be("Đã kiểm tra và đình chỉ sân vi phạm.");
        resolved.ResolvedByAdminId.Should().Be(adminId);
        resolved.ResolvedAt.Should().NotBeNull();
        notifier.Verify(n => n.CreateNotificationAsync(
            reporter.Id,
            It.IsAny<string>(),
            It.Is<string>(m => m.Contains("Đã kiểm tra và đình chỉ sân vi phạm."))), Times.Once);
    }
}
