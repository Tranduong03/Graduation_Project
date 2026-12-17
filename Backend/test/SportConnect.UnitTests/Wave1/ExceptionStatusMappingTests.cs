using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportConnect.API.Middleware;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Team;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Services.Owner;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Matches;
using SportConnect.Application.Services.Public;
using SportConnect.Application.Services.Teams;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave1;

public class ExceptionStatusMappingTests
{
    [Fact]
    public async Task BookingService_ThrowsNotFoundAndBadRequestAppExceptions()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date.AddDays(2).AddHours(10);

        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        db.Bookings.Add(new Booking { BookerId = Guid.NewGuid(), CourtId = courtId, StartTime = start, EndTime = start.AddHours(1), Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAvailabilityAsync(Guid.NewGuid(), DateTime.UtcNow.Date.AddDays(1)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateBookingAsync(Guid.NewGuid(), new CreateBookingDto { CourtId = Guid.NewGuid(), StartTime = start, EndTime = start.AddHours(1) }));
        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateBookingAsync(Guid.NewGuid(), new CreateBookingDto { CourtId = courtId, StartTime = start, EndTime = start.AddHours(1) }));
    }

    [Fact]
    public async Task MatchService_ThrowsNotFoundForbiddenAndBadRequestAppExceptions()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = hostId, Username = "h", Email = "h@test.com" },
            new User { Id = otherId, Username = "o", Email = "o@test.com" });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, Mock.Of<INotificationService>(), new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        await Assert.ThrowsAsync<NotFoundException>(() => service.JoinMatchAsync(Guid.NewGuid(), otherId));

        var match = await service.CreateMatchAsync(hostId, new CreateMatchDto { Title = "M", MaxPlayers = 4 });
        await Assert.ThrowsAsync<BadRequestException>(() => service.JoinMatchAsync(match.Id, hostId));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CancelMatchAsync(match.Id, otherId));
    }

    [Fact]
    public async Task OwnerVenueService_ThrowsNotFoundForbiddenAndBadRequestAppExceptions()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var venue = new Venue { OwnerId = ownerId, Name = "V", Address = "A", SportTypes = new List<string> { "Cầu lông" } };
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var venueService = new VenueManagementService(uow);
        var courtService = new CourtManagementService(uow);

        await Assert.ThrowsAsync<NotFoundException>(() => venueService.UpdateVenueAsync(Guid.NewGuid(), ownerId, new UpdateVenueDto { Name = "X", Address = "Y" }));

        await Assert.ThrowsAsync<ForbiddenException>(() => courtService.AddCourtAsync(venue.Id, otherOwnerId, new CreateCourtDto { CourtName = "C1" }));

        await Assert.ThrowsAsync<BadRequestException>(() => courtService.AddCourtAsync(venue.Id, ownerId, new CreateCourtDto { CourtName = "C1", SportType = "Golf" }));
    }

    [Fact]
    public async Task ReviewAndTeamAndUserServices_ThrowAppExceptionsInsteadOfRawException()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = userId, Username = "u1", Email = "u1@test.com" },
            new User { Id = otherId, Username = "u2", Email = "u2@test.com" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C" });
        db.Bookings.Add(new Booking { Id = bookingId, BookerId = userId, CourtId = courtId, Status = "CONFIRMED", TotalPrice = 50000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var reviewService = new ReviewService(uow);
        var teamService = new TeamService(uow);
        var userProfileService = new UserProfileService(uow);

        await Assert.ThrowsAsync<BadRequestException>(() => reviewService.CreateReviewAsync(userId, new CreateReviewDto { BookingId = bookingId, Rating = 0 }));
        await Assert.ThrowsAsync<ForbiddenException>(() => reviewService.CreateReviewAsync(otherId, new CreateReviewDto { BookingId = bookingId, Rating = 5 }));

        var team = await teamService.CreateTeamAsync(userId, new CreateTeamDto { Name = "T" });
        await Assert.ThrowsAsync<ForbiddenException>(() => teamService.DeleteTeamAsync(team.Id, otherId));

        await Assert.ThrowsAsync<NotFoundException>(() => userProfileService.UpdateUserProfileAsync(Guid.NewGuid(), new UpdateProfileDto { FullName = "X" }));
    }

    [Fact]
    public async Task MatchService_CreateMatchAsync_ThrowsTypedExceptionsWithErrorCodes()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var bookerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "V", Address = "A" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        db.Bookings.Add(new Booking { Id = bookingId, BookerId = bookerId, CourtId = courtId, StartTime = DateTime.UtcNow.AddDays(1), EndTime = DateTime.UtcNow.AddDays(1).AddHours(1), Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new MatchService(uow, Mock.Of<INotificationService>(), new MatchGuestService(uow), NullLogger<MatchService>.Instance);

        var notFound = await Assert.ThrowsAsync<NotFoundException>(() => service.CreateMatchAsync(bookerId, new CreateMatchDto { BookingId = Guid.NewGuid(), Title = "M", MaxPlayers = 4 }));
        notFound.ErrorCode.Should().Be(SportConnect.Core.Constants.ErrorCodes.MatchBookingNotFound);

        var forbidden = await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateMatchAsync(otherId, new CreateMatchDto { BookingId = bookingId, Title = "M", MaxPlayers = 4 }));
        forbidden.ErrorCode.Should().Be(SportConnect.Core.Constants.ErrorCodes.MatchOnlyBookerCanCreate);

        await service.CreateMatchAsync(bookerId, new CreateMatchDto { BookingId = bookingId, Title = "M", MaxPlayers = 4 });
        var duplicate = await Assert.ThrowsAsync<BadRequestException>(() => service.CreateMatchAsync(bookerId, new CreateMatchDto { BookingId = bookingId, Title = "M2", MaxPlayers = 4 }));
        duplicate.ErrorCode.Should().Be(SportConnect.Core.Constants.ErrorCodes.MatchAlreadyCreatedForBooking);
    }

    [Fact]
    public async Task Middleware_MapsDomainExceptionsTo400_401_403_404WithLocalizedJson()
    {
        var localizer = new JsonLocalizationService();

        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var slotStart = DateTime.UtcNow.Date.AddDays(2).AddHours(14);

        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "V", Address = "A", SportTypes = ["Cầu lông"], OperatingStartHour = TimeSpan.FromHours(6), OperatingEndHour = TimeSpan.FromHours(22) });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "C1" });
        db.Bookings.Add(new Booking { BookerId = Guid.NewGuid(), CourtId = courtId, StartTime = slotStart, EndTime = slotStart.AddHours(1), Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var courtService = new CourtManagementService(uow);

        var ex400 = await Assert.ThrowsAsync<BadRequestException>(() =>
            bookingService.CreateBookingAsync(Guid.NewGuid(), new CreateBookingDto { CourtId = courtId, StartTime = slotStart, EndTime = slotStart.AddHours(1) }));

        var ex400Dynamic = await Assert.ThrowsAsync<BadRequestException>(() =>
            courtService.AddCourtAsync(venueId, ownerId, new CreateCourtDto { CourtName = "C2", SportType = "Golf" }));

        var ex403 = await Assert.ThrowsAsync<ForbiddenException>(() =>
            courtService.AddCourtAsync(venueId, otherOwnerId, new CreateCourtDto { CourtName = "C2" }));

        var ex404 = await Assert.ThrowsAsync<NotFoundException>(() =>
            bookingService.GetAvailabilityAsync(Guid.NewGuid(), DateTime.UtcNow.Date.AddDays(1)));

        var ex401 = new UnauthorizedException("Tài khoản của bạn đã bị khóa.", SportConnect.Core.Constants.ErrorCodes.AuthAccountLocked);

        await AssertMiddlewareResponseAsync(localizer, ex400, "vi", 400, "Khung giờ đã chọn không còn trống.");
        await AssertMiddlewareResponseAsync(localizer, ex400, "en", 400, "The selected time slot is no longer available.");
        await AssertMiddlewareResponseAsync(localizer, ex400Dynamic, "vi", 400, "Cơ sở thể thao không hỗ trợ môn: Golf.");
        await AssertMiddlewareResponseAsync(localizer, ex400Dynamic, "en", 400, "Venue does not support the sport type: Golf.");
        await AssertMiddlewareResponseAsync(localizer, ex401, "en", 401, "Your account has been locked.");
        await AssertMiddlewareResponseAsync(localizer, ex403, "vi", 403, "Bạn không có quyền truy cập cơ sở này.");
        await AssertMiddlewareResponseAsync(localizer, ex403, "en", 403, "Unauthorized access to venue.");
        await AssertMiddlewareResponseAsync(localizer, ex404, "vi", 404, "Không tìm thấy cơ sở thể thao.");
        await AssertMiddlewareResponseAsync(localizer, ex404, "en", 404, "Venue not found");
    }

    private static async Task AssertMiddlewareResponseAsync(
        ILocalizationService localizer,
        Exception thrown,
        string acceptLanguage,
        int expectedStatusCode,
        string expectedMessage)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Headers["Accept-Language"] = acceptLanguage;

        var middleware = new GlobalExceptionMiddleware(
            _ => throw thrown,
            NullLogger<GlobalExceptionMiddleware>.Instance,
            localizer);

        await middleware.InvokeAsync(context);
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        using var json = JsonDocument.Parse(await reader.ReadToEndAsync());

        context.Response.StatusCode.Should().Be(expectedStatusCode);
        json.RootElement.GetProperty("isSuccess").GetBoolean().Should().BeFalse();
        json.RootElement.GetProperty("message").GetString().Should().Be(expectedMessage);
    }
}
