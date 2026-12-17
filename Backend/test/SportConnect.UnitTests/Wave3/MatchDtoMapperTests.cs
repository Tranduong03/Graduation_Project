using FluentAssertions;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using MatchEntity = SportConnect.Core.Entities.Match;
using SportConnect.Application.Services.Matches;

namespace SportConnect.UnitTests.Wave3;

public class MatchDtoMapperTests
{
    [Fact]
    public async Task MapToDtosAsync_And_MapToDtoAsync_ProduceIdenticalDtosWithVenueGuestAndFallbackFields()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var hostId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var start = new DateTime(2026, 6, 15, 18, 0, 0, DateTimeKind.Utc);
        var end = start.AddHours(2);

        db.Users.AddRange(
            new User { Id = hostId, Username = "host", Email = "host@t.com", FullName = "Host Name" },
            new User { Id = memberId, Username = "mem", Email = "mem@t.com", FullName = null },
            new User { Id = guestId, Username = "guest_12345678", Email = "guest_abc@sportconnect.guest", FullName = "Khách Mời" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = hostId, Name = "Sân VIP", Address = "12 Nguyễn Huệ, Quận 1" });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "Sân 2" });
        db.Bookings.Add(new Booking { Id = bookingId, BookerId = hostId, CourtId = courtId, StartTime = start, EndTime = end, Status = "CONFIRMED", TotalPrice = 150000m });

        var venueMatch = new MatchEntity
        {
            BookingId = bookingId,
            HostId = hostId,
            Title = "Kèo Sân VIP",
            MaxPlayers = 6,
            Status = MatchStatuses.Open,
            CustomCourtName = "Sân Riêng",
            CourtCount = 2
        };

        var customStart = new DateTime(2026, 7, 1, 9, 0, 0, DateTimeKind.Utc);
        var customEnd = customStart.AddHours(1);
        var customMatch = new MatchEntity
        {
            BookingId = null,
            HostId = hostId,
            Title = "Kèo Ngoài",
            MaxPlayers = 4,
            Status = MatchStatuses.Open,
            Province = "TP.HCM",
            District = "Quận 7",
            CustomVenueName = "Sân Tự Do",
            CustomStartTime = customStart,
            CustomEndTime = customEnd
        };

        db.Matches.AddRange(venueMatch, customMatch);
        db.MatchPlayers.AddRange(
            new MatchPlayer { MatchId = venueMatch.Id, UserId = memberId, Status = MatchStatuses.PlayerApproved },
            new MatchPlayer { MatchId = venueMatch.Id, UserId = guestId, Status = MatchStatuses.PlayerAttended },
            new MatchPlayer { MatchId = venueMatch.Id, UserId = Guid.NewGuid(), Status = MatchStatuses.PlayerRejected },
            new MatchPlayer { MatchId = customMatch.Id, UserId = memberId, Status = MatchStatuses.PlayerNoShow },
            new MatchPlayer { MatchId = customMatch.Id, UserId = guestId, Status = MatchStatuses.PlayerPending });
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var listDtos = await MatchDtoMapper.MapToDtosAsync(uow, new[] { venueMatch, customMatch });
        var singleDto = await MatchDtoMapper.MapToDtoAsync(uow, venueMatch);

        listDtos.Should().HaveCount(2);
        singleDto.Should().NotBeNull();
        singleDto.Should().BeEquivalentTo(listDtos[0]);

        singleDto!.HostName.Should().Be("Host Name");
        singleDto.VenueName.Should().Be("Sân VIP");
        singleDto.CourtName.Should().Be("Sân Riêng"); // CustomCourtName overrides Court.CourtName
        singleDto.VenueAddress.Should().Be("12 Nguyễn Huệ, Quận 1");
        singleDto.StartTime.Should().Be(start);
        singleDto.EndTime.Should().Be(end);
        singleDto.CurrentPlayers.Should().Be(3); // Host + APPROVED + ATTENDED (REJECTED excluded)
        singleDto.Players.Should().Contain(p => p.UserId == memberId && p.UserName == "mem" && !p.IsGuest);
        singleDto.Players.Should().Contain(p => p.UserId == guestId && p.IsGuest);
        singleDto.Players.Should().Contain(p => p.UserName == "Unknown" && !p.IsGuest);

        listDtos[1].VenueName.Should().Be("Sân Tự Do");
        listDtos[1].CourtName.Should().Be("N/A");
        listDtos[1].VenueAddress.Should().Be("Quận 7, TP.HCM");
        listDtos[1].StartTime.Should().Be(customStart);
        listDtos[1].EndTime.Should().Be(customEnd);
        listDtos[1].CurrentPlayers.Should().Be(2); // Host + NO_SHOW (PENDING excluded)

        (await MatchDtoMapper.MapToDtosAsync(uow, Array.Empty<MatchEntity>())).Should().BeEmpty();
        (await MatchDtoMapper.MapToDtoAsync(uow, null)).Should().BeNull();
    }
}
