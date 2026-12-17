using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.UnitTests.Wave2;

public class ActivityLogServiceTests
{
    [Fact]
    public async Task ActivityLogService_LogsIpUserAgentAndPayloadsViaIClientInfoProvider()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var clientInfo = new Mock<IClientInfoProvider>();
        clientInfo.Setup(c => c.GetIpAddress()).Returns("203.0.113.42");
        clientInfo.Setup(c => c.GetUserAgent()).Returns("SportConnect-TestAgent/1.0");

        IActivityLogService service = new ActivityLogService(db, clientInfo.Object);
        var actorId = Guid.NewGuid();

        await service.LogAsync(
            actorId,
            "Admin",
            "APPROVE_OWNER",
            "OwnerProfile",
            "target-123",
            new { Status = "Pending" },
            new { Status = "Verified" });

        var log = db.ActivityLogs.Should().ContainSingle().Subject;
        log.ActorId.Should().Be(actorId);
        log.ActorRole.Should().Be("Admin");
        log.Action.Should().Be("APPROVE_OWNER");
        log.TargetType.Should().Be("OwnerProfile");
        log.TargetId.Should().Be("target-123");
        log.IpAddress.Should().Be("203.0.113.42");
        log.UserAgent.Should().Be("SportConnect-TestAgent/1.0");
        log.OldValue.Should().Contain("Pending");
        log.NewValue.Should().Contain("Verified");
    }

    [Fact]
    public async Task StaffPermissionService_ImplementsInterface_AndChecksDatabasePermissions()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var staffId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        db.StaffVenuePermissions.Add(new StaffVenuePermission
        {
            StaffUserId = staffId,
            VenueId = venueId,
            Permission = "MANAGE_BOOKINGS",
            GrantedBy = Guid.NewGuid()
        });
        await db.SaveChangesAsync();

        IStaffPermissionService permissionService = new StaffPermissionService(db);

        (await permissionService.HasPermission(staffId, venueId, "MANAGE_BOOKINGS")).Should().BeTrue();
        (await permissionService.HasPermission(staffId, venueId, "DELETE_VENUE")).Should().BeFalse();
    }

    [Fact]
    public void HttpClientInfoProvider_ExtractsIpAndUserAgent_AndHandlesNullHttpContext()
    {
        var nullAccessor = new Mock<IHttpContextAccessor>();
        nullAccessor.SetupGet(a => a.HttpContext).Returns((HttpContext?)null);
        var nullProvider = new HttpClientInfoProvider(nullAccessor.Object);
        nullProvider.GetIpAddress().Should().BeEmpty();
        nullProvider.GetUserAgent().Should().BeEmpty();

        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.20.30.40");
        httpContext.Request.Headers["User-Agent"] = "Mozilla/5.0 SportConnect";

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext).Returns(httpContext);
        var provider = new HttpClientInfoProvider(accessor.Object);
        provider.GetIpAddress().Should().Be("10.20.30.40");
        provider.GetUserAgent().Should().Be("Mozilla/5.0 SportConnect");
    }
}
