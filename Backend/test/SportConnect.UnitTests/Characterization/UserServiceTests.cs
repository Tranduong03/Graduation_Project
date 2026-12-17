using FluentAssertions;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Recommendation;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Services.Scoring;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Recommendation;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Characterization;

public class UserServiceTests
{
    private static RecommendationService CreateRecommendationService(UnitOfWork uow, IMatchService matchService) =>
        new(
            uow,
            matchService,
            new IMatchScoringRule[]
            {
                new MatchSportScoringRule(),
                new MatchSkillScoringRule(),
                new MatchLocationScoringRule(),
                new MatchHostTrustScoringRule()
            },
            new ITeamScoringRule[]
            {
                new TeamSportScoringRule(),
                new TeamSkillScoringRule(),
                new TeamLocationScoringRule()
            });
    [Fact]
    public async Task GetAndUpdateUserProfile_PersistsAndMapsFieldsCorrectly()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User { Username = "u1", Email = "u1@test.com", FullName = "Old Name" };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new UserProfileService(uow);

        var updated = await service.UpdateUserProfileAsync(user.Id, new UpdateProfileDto
        {
            FullName = "New Name",
            SportsLevel = "Cầu lông - Trung bình",
            PreferredSports = "[\"Cầu lông\"]",
            PreferredLocations = "[\"Quận 1\"]"
        });

        updated.FullName.Should().Be("New Name");
        updated.SportsLevel.Should().Be("Cầu lông - Trung bình");

        var fetched = await service.GetUserProfileAsync(user.Id);
        fetched.Should().NotBeNull();
        fetched!.FullName.Should().Be("New Name");
    }

    [Fact]
    public async Task GetMatchRecommendationsAsync_ExcludesOwnAndJoinedMatches_AndCoversFallbacksAndDistrictExtraction()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var currentUserId = Guid.NewGuid();
        var highTrustHostId = Guid.NewGuid();
        var otherHostId = Guid.NewGuid();
        var favVenueId = Guid.NewGuid();
        var otherVenueId = Guid.NewGuid();
        var court1Id = Guid.NewGuid();
        var court2Id = Guid.NewGuid();
        var booking1Id = Guid.NewGuid();
        var booking2Id = Guid.NewGuid();

        // No PreferredSports -> must fall back to FavoriteVenue.SportTypes ("Cầu lông")
        db.Users.AddRange(
            new User
            {
                Id = currentUserId,
                Username = "seeker",
                Email = "seeker@test.com",
                SportsLevel = null,
                PreferredSports = null,
                PreferredLocations = "[\"Quận 7\"]"
            },
            new User { Id = highTrustHostId, Username = "host1", Email = "host1@test.com", TrustScore = 100.0 },
            new User { Id = otherHostId, Username = "host2", Email = "host2@test.com", TrustScore = 80.0 });

        db.Venues.AddRange(
            new Venue { Id = favVenueId, OwnerId = highTrustHostId, Name = "Sân Q7", Address = "10 Nguyễn Thị Thập, Quận 7, TP.HCM", SportTypes = new List<string> { "Cầu lông" } },
            new Venue { Id = otherVenueId, OwnerId = otherHostId, Name = "Sân Q1", Address = "20 Lê Lợi, Quận 1, TP.HCM", SportTypes = new List<string> { "Tennis" } });
        db.FavoriteVenues.Add(new FavoriteVenue { UserId = currentUserId, VenueId = favVenueId });
        db.Courts.AddRange(
            new Court { Id = court1Id, VenueId = favVenueId, CourtName = "Sân 1" },
            new Court { Id = court2Id, VenueId = otherVenueId, CourtName = "Sân 2" });
        db.Bookings.AddRange(
            new Booking { Id = booking1Id, BookerId = highTrustHostId, CourtId = court1Id, Status = "CONFIRMED", TotalPrice = 100000m },
            new Booking { Id = booking2Id, BookerId = otherHostId, CourtId = court2Id, Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        var match1 = new MatchDto { Id = Guid.NewGuid(), BookingId = booking1Id, HostId = highTrustHostId, Title = "Giao lưu tối", SkillLevel = "ALL", MaxPlayers = 4, Status = "OPEN", VenueName = "Sân Q7", Players = new() };
        var matchTitleFallback = new MatchDto { Id = Guid.NewGuid(), BookingId = booking2Id, HostId = otherHostId, Title = "Đánh Cầu lông giao lưu", SkillLevel = null, MaxPlayers = 4, Status = "OPEN", VenueName = "Sân Q1", Players = new() };
        var joinedMatch = new MatchDto { Id = Guid.NewGuid(), HostId = otherHostId, Title = "Đã join", Status = "OPEN", Players = new() { new MatchPlayerDto { UserId = currentUserId, Status = "APPROVED" } } };
        var ownMatch = new MatchDto { Id = Guid.NewGuid(), HostId = currentUserId, Title = "Của tôi", Status = "OPEN", Players = new() };

        var matchServiceMock = new Mock<IMatchService>();
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(new[] { matchTitleFallback, joinedMatch, ownMatch, match1 });

        using var uow = new UnitOfWork(db);
        var service = CreateRecommendationService(uow, matchServiceMock.Object);

        var recs = (await service.GetMatchRecommendationsAsync(currentUserId)).ToList();

        recs.Should().HaveCount(2); // Own & already-joined excluded
        recs[0].Match.Id.Should().Be(match1.Id);
        // 40 (fav venue sport) + 30 (OPEN==ALL) + 20 (Quận 7) + 10 (trust 100*0.1) = 100
        recs[0].MatchScore.Should().Be(100);
        recs[0].MatchReasons.Should().Contain("Người tổ chức uy tín cao ⭐");

        recs[1].Match.Id.Should().Be(matchTitleFallback.Id);
        // 30 (title fallback) + 15 (null SkillLevel) + 10 (ExtractDistrict -> Quận 1) + 8 (trust 80*0.1) = 63
        recs[1].MatchScore.Should().Be(63);
        recs[1].MatchReasons.Should().Contain("Địa điểm: Quận 1");
    }

    [Fact]
    public async Task GetTeamRecommendationsAsync_And_QuickMatchAsync_MapMembersAndFilterCorrectly()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var captainId = Guid.NewGuid();
        var member2Id = Guid.NewGuid();

        db.Users.AddRange(
            new User
            {
                Id = userId,
                Username = "u1",
                Email = "u1@test.com",
                SportsLevel = "Trung bình",
                PreferredSports = "[\"Pickleball\"]",
                PreferredLocations = "[\"Thủ Đức\"]"
            },
            new User { Id = captainId, Username = "cap", Email = "cap@test.com", FullName = "Captain A" },
            new User { Id = member2Id, Username = "m2", Email = "m2@test.com", FullName = "Member B" });

        var teamMatching = new Team
        {
            Name = "Team Thủ Đức",
            SportType = "Pickleball",
            SkillLevel = "INTERMEDIATE",
            Location = "TP Thủ Đức",
            CreatorId = captainId,
            Status = "ACTIVE"
        };
        var teamOwn = new Team { Name = "My Own Team", SportType = "Pickleball", CreatorId = userId, Status = "ACTIVE" };
        db.Teams.AddRange(teamMatching, teamOwn);
        db.TeamMembers.AddRange(
            new TeamMember { TeamId = teamMatching.Id, UserId = captainId, Role = "CAPTAIN", Status = "APPROVED" },
            new TeamMember { TeamId = teamMatching.Id, UserId = member2Id, Role = "MEMBER", Status = "PENDING" });
        await db.SaveChangesAsync();

        var matchServiceMock = new Mock<IMatchService>();
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(new[]
        {
            new MatchDto { Id = Guid.NewGuid(), HostId = captainId, Title = "Pickleball sáng", SkillLevel = "INTERMEDIATE", VenueName = "Sân Thủ Đức", MaxPlayers = 4, CurrentPlayers = 3, Players = new() },
            new MatchDto { Id = Guid.NewGuid(), HostId = captainId, Title = "Pickleball tối", SkillLevel = "INTERMEDIATE", VenueName = "Sân Thủ Đức", MaxPlayers = 6, CurrentPlayers = 2, Players = new() }
        });

        using var uow = new UnitOfWork(db);
        var service = CreateRecommendationService(uow, matchServiceMock.Object);

        var teamRecs = (await service.GetTeamRecommendationsAsync(userId)).ToList();
        teamRecs.Should().HaveCount(1);
        teamRecs[0].Team.Name.Should().Be("Team Thủ Đức");
        teamRecs[0].Team.CreatorName.Should().Be("Captain A");
        teamRecs[0].Team.MemberCount.Should().Be(1); // Only APPROVED counts
        teamRecs[0].Team.Members.Should().HaveCount(2);
        teamRecs[0].MatchScore.Should().Be(100); // 45 + 30 + 25

        var quick = await service.QuickMatchAsync(userId, new QuickMatchRequestDto
        {
            SportType = "Pickleball",
            SkillLevel = "Trung bình",
            PreferredLocation = "Thủ Đức"
        });
        quick.Should().NotBeNull();
        quick!.Title.Should().Be("Pickleball tối");
    }
}
