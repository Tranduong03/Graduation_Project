using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Options;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Matches;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Public;
using SportConnect.Application.Services.Users;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using Xunit;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.UnitTests;

public class GroupAEndpointsTests
{
    [Fact]
    public async Task Booking_GetById_And_CancelUnpaidOnly_EnforcePermissionsAndStatus()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var bookerId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = ownerId, Username = "owner", Email = "owner@test.com", PasswordHash = "x" },
            new User { Id = bookerId, Username = "booker", Email = "booker@test.com", FullName = "Booker A", Phone = "0901", PasswordHash = "x" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "Venue A", Address = "Addr A", Status = "ACTIVE" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "Court 1", Status = "AVAILABLE" });

        var holdingBooking = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(8),
            EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(9),
            TotalPrice = 150000m,
            Status = "HOLDING",
            HoldExpiresAt = DateTime.UtcNow.AddMinutes(3)
        };
        var pendingBooking = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(10),
            EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(11),
            TotalPrice = 150000m,
            Status = "PENDING"
        };
        var confirmedBooking = new Booking
        {
            BookerId = bookerId,
            CourtId = courtId,
            StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(12),
            EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(13),
            TotalPrice = 150000m,
            Status = "CONFIRMED"
        };
        db.Bookings.AddRange(holdingBooking, pendingBooking, confirmedBooking);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());

        // Booker, Owner, Admin can view; stranger gets Forbidden
        (await service.GetBookingByIdAsync(pendingBooking.Id, bookerId, isAdmin: false)).Id.Should().Be(pendingBooking.Id);
        (await service.GetBookingByIdAsync(pendingBooking.Id, ownerId, isAdmin: false)).BookerName.Should().Be("Booker A");
        (await service.GetBookingByIdAsync(pendingBooking.Id, strangerId, isAdmin: true)).Id.Should().Be(pendingBooking.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetBookingByIdAsync(pendingBooking.Id, strangerId, isAdmin: false));

        // V1 rule: stranger forbidden, CONFIRMED & PENDING blocked (contact owner), HOLDING succeeds
        await Assert.ThrowsAsync<ForbiddenException>(() => service.CancelBookingAsync(pendingBooking.Id, strangerId));
        var confirmedEx = await Assert.ThrowsAsync<BadRequestException>(() => service.CancelBookingAsync(confirmedBooking.Id, bookerId));
        confirmedEx.ErrorCode.Should().Be(ErrorCodes.BookingContactOwnerToCancel);
        var pendingEx = await Assert.ThrowsAsync<BadRequestException>(() => service.CancelBookingAsync(pendingBooking.Id, bookerId));
        pendingEx.ErrorCode.Should().Be(ErrorCodes.BookingContactOwnerToCancel);

        (await service.CancelBookingAsync(holdingBooking.Id, bookerId)).Should().BeTrue();
        db.Bookings.Single(b => b.Id == holdingBooking.Id).Status.Should().Be("CANCELLED");
    }

    [Fact]
    public async Task OwnerBooking_CreateOwnerBooking_CreatesConfirmedAndRejectsOverlapOrUnauthorized()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();

        db.Users.Add(new User { Id = ownerId, Username = "owner", Email = "owner@test.com", FullName = "Owner Walkin", PasswordHash = "x" });
        db.Venues.Add(new Venue
        {
            Id = venueId,
            OwnerId = ownerId,
            Name = "Venue Walkin",
            Address = "Addr",
            Status = "ACTIVE",
            OperatingStartHour = TimeSpan.FromHours(6),
            OperatingEndHour = TimeSpan.FromHours(22)
        });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1", Status = "AVAILABLE" });
        db.PriceRules.Add(new PriceRule
        {
            VenueId = venueId,
            StartHour = TimeSpan.FromHours(6),
            EndHour = TimeSpan.FromHours(22),
            Price = 120000m
        });
        await db.SaveChangesAsync();

        var tomorrow = VietnamTime.Now.Date.AddDays(1);
        var dto = new CreateOwnerBookingDto
        {
            CourtId = courtId,
            StartTime = tomorrow.AddHours(9),
            EndTime = tomorrow.AddHours(10),
            Status = "CONFIRMED"
        };

        using var uow = new UnitOfWork(db);
        var service = new OwnerBookingService(uow, new PricingRuleSelector());

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateOwnerBookingAsync(otherOwnerId, dto));

        var created = await service.CreateOwnerBookingAsync(ownerId, dto);
        created.Status.Should().Be("CONFIRMED");
        created.TotalPrice.Should().Be(120000m);

        // Overlap rejected
        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateOwnerBookingAsync(ownerId, dto));
    }

    [Fact]
    public async Task OwnerVenue_UpdateVenueStatus_AllowsActiveInactiveToggleAndBlocksPending()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var activeVenue = new Venue { OwnerId = ownerId, Name = "V1", Address = "A1", Status = "ACTIVE" };
        var pendingVenue = new Venue { OwnerId = ownerId, Name = "V2", Address = "A2", Status = "PENDING_APPROVAL" };
        db.Venues.AddRange(activeVenue, pendingVenue);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new VenueManagementService(uow);

        var paused = await service.UpdateVenueStatusAsync(activeVenue.Id, ownerId, "INACTIVE");
        paused.Status.Should().Be("INACTIVE");

        var resumed = await service.UpdateVenueStatusAsync(activeVenue.Id, ownerId, "ACTIVE");
        resumed.Status.Should().Be("ACTIVE");

        await Assert.ThrowsAsync<BadRequestException>(() => service.UpdateVenueStatusAsync(pendingVenue.Id, ownerId, "ACTIVE"));
        await Assert.ThrowsAsync<BadRequestException>(() => service.UpdateVenueStatusAsync(activeVenue.Id, ownerId, "REJECTED"));
    }

    [Fact]
    public async Task Match_MyMatches_Update_RemovePlayer_And_Complete_WorkEndToEnd()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "host@test.com", FullName = "Host", PasswordHash = "x" },
            new User { Id = playerId, Username = "p1", Email = "p1@test.com", FullName = "Player 1", PasswordHash = "x" });

        var match = new MatchEntity
        {
            HostId = hostId,
            Title = "Initial Match",
            MaxPlayers = 2,
            Status = MatchStatuses.Full,
            CustomVenueName = "Sân A"
        };
        db.Matches.Add(match);
        db.MatchPlayers.Add(new MatchPlayer
        {
            MatchId = match.Id,
            UserId = playerId,
            Status = MatchStatuses.PlayerApproved
        });
        await db.SaveChangesAsync();

        var notifMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        var guestService = new MatchGuestService(uow);
        var service = new MatchService(uow, notifMock.Object, guestService, NullLogger<MatchService>.Instance);

        // MyMatches returns for both host and joined player, empty for stranger
        (await service.GetMyMatchesAsync(hostId, null)).Should().ContainSingle(m => m.Id == match.Id);
        (await service.GetMyMatchesAsync(playerId, null)).Should().ContainSingle(m => m.Id == match.Id);
        (await service.GetMyMatchesAsync(otherId, null)).Should().BeEmpty();

        // UpdateMatch: increasing MaxPlayers re-opens FULL match
        var updated = await service.UpdateMatchAsync(match.Id, hostId, new UpdateMatchDto
        {
            Title = "Updated Match",
            MaxPlayers = 4,
            CustomVenueName = "Sân B"
        });
        updated.Title.Should().Be("Updated Match");
        updated.Status.Should().Be(MatchStatuses.Open);

        // RemovePlayer removes participant & notifies non-guest
        await service.RemovePlayerAsync(match.Id, hostId, playerId);
        db.MatchPlayers.Where(mp => mp.MatchId == match.Id).Should().BeEmpty();
        notifMock.Verify(n => n.CreateNotificationAsync(playerId, It.IsAny<string>(), It.IsAny<string>()), Times.Once);

        // CompleteMatch transitions status & blocks subsequent updates
        (await service.CompleteMatchAsync(match.Id, hostId)).Should().BeTrue();
        db.Matches.Single(m => m.Id == match.Id).Status.Should().Be(MatchStatuses.Completed);
        await Assert.ThrowsAsync<BadRequestException>(() => service.UpdateMatchAsync(match.Id, hostId, new UpdateMatchDto { Title = "X", MaxPlayers = 4 }));
    }

    [Fact]
    public async Task Review_UpdateAndDelete_RecalculateVenueRating()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var venueId = Guid.NewGuid();

        db.Users.Add(new User { Id = userId, Username = "u1", Email = "u1@test.com", FullName = "User 1", PasswordHash = "x" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A", AverageRating = 5, ReviewCount = 1 });
        var review = new Review { VenueId = venueId, UserId = userId, BookingId = Guid.NewGuid(), Rating = 5, Comment = "Good" };
        db.Reviews.Add(review);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new ReviewService(uow);

        var updated = await service.UpdateReviewAsync(review.Id, userId, new UpdateReviewDto { Rating = 3, Comment = "OK" });
        updated.Rating.Should().Be(3);
        db.Venues.Single(v => v.Id == venueId).AverageRating.Should().Be(3.0);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteReviewAsync(review.Id, Guid.NewGuid(), isAdmin: false));

        // Admin can delete any review; venue resets to 0
        (await service.DeleteReviewAsync(review.Id, adminId, isAdmin: true)).Should().BeTrue();
        db.Venues.Single(v => v.Id == venueId).ReviewCount.Should().Be(0);
        db.Venues.Single(v => v.Id == venueId).AverageRating.Should().Be(0.0);
    }

    [Fact]
    public async Task UserProfile_GetPublicProfile_HidesGuestAndInactiveUsers()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var activeUser = new User { Username = "player1", Email = "p1@test.com", FullName = "Player One", TrustScore = 95, Status = true, PasswordHash = "x" };
        var guestUser = new User { Username = "guest1", Email = "g1@sportconnect.guest", FullName = "Guest", Status = true, PasswordHash = "x" };
        var lockedUser = new User { Username = "locked1", Email = "l1@test.com", FullName = "Locked", Status = false, PasswordHash = "x" };
        db.Users.AddRange(activeUser, guestUser, lockedUser);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new UserProfileService(uow);

        var publicProfile = await service.GetPublicUserProfileAsync(activeUser.Id);
        publicProfile.Should().NotBeNull();
        publicProfile!.Username.Should().Be("player1");
        publicProfile.TrustScore.Should().Be(95);

        (await service.GetPublicUserProfileAsync(guestUser.Id)).Should().BeNull();
        (await service.GetPublicUserProfileAsync(lockedUser.Id)).Should().BeNull();
    }

    [Fact]
    public async Task CloudinaryMediaStorage_ValidatesFileAndUploadsSignedRequest()
    {
        var handler = new FakeCloudinaryHandler();
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new CloudinarySettings
        {
            CloudName = "demo-cloud",
            ApiKey = "test-key",
            ApiSecret = "test-secret",
            DefaultFolder = "sportconnect"
        });
        var service = new CloudinaryMediaStorageService(httpClient, options, NullLogger<CloudinaryMediaStorageService>.Instance);

        // Invalid extension rejected
        using var badStream = new MemoryStream(Encoding.UTF8.GetBytes("not-an-image"));
        var badEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UploadImageAsync(badStream, "script.exe", "application/octet-stream", badStream.Length));
        badEx.ErrorCode.Should().Be(ErrorCodes.MediaInvalidFileType);

        // Valid upload succeeds and hits Cloudinary endpoint
        using var validStream = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        var result = await service.UploadImageAsync(validStream, "avatar.jpg", "image/jpeg", validStream.Length, "avatars");
        result.Url.Should().Be("https://res.cloudinary.com/demo-cloud/image/upload/v1/avatars/sample.jpg");
        result.PublicId.Should().Be("avatars/sample");
        handler.LastRequestUri.Should().Be("https://api.cloudinary.com/v1_1/demo-cloud/image/upload");
    }

    private sealed class FakeCloudinaryHandler : HttpMessageHandler
    {
        public string? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri?.ToString();
            var json = """
                {
                  "secure_url": "https://res.cloudinary.com/demo-cloud/image/upload/v1/avatars/sample.jpg",
                  "public_id": "avatars/sample",
                  "format": "jpg",
                  "bytes": 4,
                  "width": 100,
                  "height": 100
                }
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
