using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Recommendation;
using SportConnect.Application.Services.Scoring;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Recommendation;
using SportConnect.Application.Services.Teams;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave2;

public class RecommendationServiceTests
{
    private static IReadOnlyList<IMatchScoringRule> CreateDefaultMatchRules() =>
        new IMatchScoringRule[]
        {
            new MatchSportScoringRule(),
            new MatchSkillScoringRule(),
            new MatchLocationScoringRule(),
            new MatchHostTrustScoringRule()
        };

    private static IReadOnlyList<ITeamScoringRule> CreateDefaultTeamRules() =>
        new ITeamScoringRule[]
        {
            new TeamSportScoringRule(),
            new TeamSkillScoringRule(),
            new TeamLocationScoringRule()
        };

    [Fact]
    public async Task GetMatchRecommendationsAsync_BatchesQueriesWithoutPerItemGetById_AndPreservesScoringParity()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var host1Id = Guid.NewGuid();
        var host2Id = Guid.NewGuid();
        var favVenue1Id = Guid.NewGuid();
        var favVenue2Id = Guid.NewGuid();
        var otherVenueId = Guid.NewGuid();
        var court1Id = Guid.NewGuid();
        var court2Id = Guid.NewGuid();
        var court3Id = Guid.NewGuid();

        db.Users.AddRange(
            new User
            {
                Id = userId,
                Username = "seeker",
                Email = "seeker@test.com",
                SportsLevel = null,
                PreferredSports = null,
                PreferredLocations = "[\"Quận 7\"]"
            },
            new User { Id = host1Id, Username = "h1", Email = "h1@test.com", TrustScore = 100 },
            new User { Id = host2Id, Username = "h2", Email = "h2@test.com", TrustScore = 80 });

        db.Venues.AddRange(
            new Venue { Id = favVenue1Id, OwnerId = host1Id, Name = "Sân Q7", Address = "10 Nguyễn Thị Thập, Quận 7, TP.HCM", SportTypes = new List<string> { "Cầu lông" } },
            new Venue { Id = favVenue2Id, OwnerId = host1Id, Name = "Sân Q2", Address = "15 Thảo Điền, Quận 2, TP.HCM", SportTypes = new List<string> { "Pickleball" } },
            new Venue { Id = otherVenueId, OwnerId = host2Id, Name = "Sân Q1", Address = "20 Lê Lợi, Quận 1, TP.HCM", SportTypes = new List<string> { "Tennis" } });

        db.FavoriteVenues.AddRange(
            new FavoriteVenue { UserId = userId, VenueId = favVenue1Id },
            new FavoriteVenue { UserId = userId, VenueId = favVenue2Id });

        db.Courts.AddRange(
            new Court { Id = court1Id, VenueId = favVenue1Id, CourtName = "C1" },
            new Court { Id = court2Id, VenueId = favVenue2Id, CourtName = "C2" },
            new Court { Id = court3Id, VenueId = otherVenueId, CourtName = "C3" });

        var bookingIds = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
        db.Bookings.AddRange(
            new Booking { Id = bookingIds[0], BookerId = host1Id, CourtId = court1Id, Status = "CONFIRMED", TotalPrice = 100000m },
            new Booking { Id = bookingIds[1], BookerId = host1Id, CourtId = court2Id, Status = "CONFIRMED", TotalPrice = 100000m },
            new Booking { Id = bookingIds[2], BookerId = host2Id, CourtId = court3Id, Status = "CONFIRMED", TotalPrice = 100000m },
            new Booking { Id = bookingIds[3], BookerId = host2Id, CourtId = court3Id, Status = "CONFIRMED", TotalPrice = 100000m });
        await db.SaveChangesAsync();

        var matches = new[]
        {
            new MatchDto { Id = Guid.NewGuid(), BookingId = bookingIds[2], HostId = host2Id, Title = "Đánh Cầu lông giao lưu", SkillLevel = null, VenueName = "Sân Q1", Players = new() },
            new MatchDto { Id = Guid.NewGuid(), BookingId = bookingIds[0], HostId = host1Id, Title = "Giao lưu tối", SkillLevel = "ALL", VenueName = "Sân Q7", Players = new() },
            new MatchDto { Id = Guid.NewGuid(), BookingId = bookingIds[1], HostId = host1Id, Title = "Pickleball chiều", SkillLevel = "ALL", VenueName = "Sân Q2", Players = new() },
            new MatchDto { Id = Guid.NewGuid(), BookingId = bookingIds[3], HostId = host2Id, Title = "Tennis sáng", SkillLevel = "ALL", VenueName = "Sân Q1", Players = new() },
            new MatchDto { Id = Guid.NewGuid(), HostId = userId, Title = "Own match", Status = "OPEN", Players = new() }
        };

        var matchServiceMock = new Mock<IMatchService>();
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(matches);

        using var innerUow = new UnitOfWork(db);
        var countingUow = new CountingUnitOfWork(innerUow);

        var service = new RecommendationService(
            countingUow,
            matchServiceMock.Object,
            CreateDefaultMatchRules(),
            CreateDefaultTeamRules());

        var recs = (await service.GetMatchRecommendationsAsync(userId)).ToList();

        recs.Should().HaveCount(4);
        recs[0].Match.Id.Should().Be(matches[1].Id);
        recs[0].MatchScore.Should().Be(100);
        recs[1].Match.Id.Should().Be(matches[2].Id);
        recs[1].MatchScore.Should().Be(90); // 40 (fav Pickleball) + 30 (OPEN==ALL) + 10 (Quận 2) + 10 (host 100*0.1)
        recs[2].Match.Id.Should().Be(matches[0].Id);
        recs[2].MatchScore.Should().Be(63); // 30 (title fallback Cầu lông) + 15 (null) + 10 (Quận 1) + 8 (host 80*0.1)

        // Ensure Booking / Court / Venue / Host Users are NOT fetched per-item via GetByIdAsync in the loop!
        countingUow.GetByIdCalls<Booking>().Should().Be(0);
        countingUow.GetByIdCalls<Court>().Should().Be(0);
        countingUow.GetByIdCalls<Venue>().Should().Be(0);
        countingUow.GetByIdCalls<User>().Should().Be(1); // Only current user lookup!
        countingUow.FindCalls<Booking>().Should().Be(1);
        countingUow.FindCalls<Court>().Should().Be(1);
        countingUow.FindCalls<Venue>().Should().BeLessThanOrEqualTo(2); // fav venues + match venues
        countingUow.FindCalls<User>().Should().Be(1); // batch hosts lookup
    }

    [Fact]
    public async Task GetTeamRecommendationsAsync_And_TeamService_ShareTeamMapperWithBatchLoading()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var creatorAId = Guid.NewGuid();
        var creatorBId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = userId, Username = "u", Email = "u@t.com", SportsLevel = "Trung bình", PreferredSports = "[\"Pickleball\"]", PreferredLocations = "[\"Thủ Đức\"]" },
            new User { Id = creatorAId, Username = "ca", Email = "ca@t.com", FullName = "Creator A" },
            new User { Id = creatorBId, Username = "cb", Email = "cb@t.com", FullName = "Creator B" },
            new User { Id = memberId, Username = "mem", Email = "mem@t.com", FullName = "Member X" });

        var team1 = new Team { Name = "Team A", SportType = "Pickleball", SkillLevel = "INTERMEDIATE", Location = "TP Thủ Đức", CreatorId = creatorAId, Status = "ACTIVE" };
        var team2 = new Team { Name = "Team B", SportType = "Cầu lông", SkillLevel = "ADVANCED", Location = "Quận 1", CreatorId = creatorBId, Status = "ACTIVE" };
        var teamJoined = new Team { Name = "Joined Team", SportType = "Pickleball", CreatorId = creatorAId, Status = "ACTIVE" };
        db.Teams.AddRange(team1, team2, teamJoined);
        db.TeamMembers.AddRange(
            new TeamMember { TeamId = team1.Id, UserId = creatorAId, Role = "CAPTAIN", Status = "APPROVED" },
            new TeamMember { TeamId = team1.Id, UserId = memberId, Role = "MEMBER", Status = "PENDING" },
            new TeamMember { TeamId = team2.Id, UserId = creatorBId, Role = "CAPTAIN", Status = "APPROVED" },
            new TeamMember { TeamId = teamJoined.Id, UserId = userId, Role = "MEMBER", Status = "APPROVED" });
        await db.SaveChangesAsync();

        using var innerUow = new UnitOfWork(db);
        var countingUow = new CountingUnitOfWork(innerUow);
        var recService = new RecommendationService(
            countingUow,
            Mock.Of<IMatchService>(),
            CreateDefaultMatchRules(),
            CreateDefaultTeamRules());

        var recs = (await recService.GetTeamRecommendationsAsync(userId)).ToList();

        recs.Should().HaveCount(2);
        recs[0].Team.Name.Should().Be("Team A");
        recs[0].MatchScore.Should().Be(100);
        recs[0].Team.MemberCount.Should().Be(1);
        recs[0].Team.Members.Should().HaveCount(2);
        recs[0].Team.CreatorName.Should().Be("Creator A");
        recs[1].Team.Name.Should().Be("Team B");
        recs[1].MatchScore.Should().Be(25); // 15 (skill mismatch) + 10 (location mismatch)

        // Batch TeamMapper: zero per-team creator GetByIdAsync and only single batch queries for TeamMember + User
        countingUow.GetByIdCalls<User>().Should().Be(1); // only current user
        countingUow.FindCalls<TeamMember>().Should().Be(2); // user memberships + batch team members
        countingUow.FindCalls<User>().Should().Be(1); // batch creators + members

        // Verify TeamService also works identically via shared TeamMapper
        var teamService = new TeamService(innerUow);
        var allTeams = (await teamService.GetAllTeamsAsync(null, null)).ToList();
        allTeams.Should().HaveCount(3);
        allTeams.Single(t => t.Id == team1.Id).MemberCount.Should().Be(1);
    }

    [Fact]
    public async Task CustomMatchScoringRule_ExtendsScoreWithoutModifyingRecommendationService_AndHandlesMissingUserAndQuickMatch()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var hostId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Username = "u", Email = "u@t.com" });
        await db.SaveChangesAsync();

        var match = new MatchDto { Id = Guid.NewGuid(), HostId = hostId, Title = "Any Match", VenueName = "Sân A", MaxPlayers = 4, CurrentPlayers = 1, Players = new() };
        var matchServiceMock = new Mock<IMatchService>();
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(new[] { match });

        var extraRule = new Mock<IMatchScoringRule>();
        extraRule.Setup(r => r.Evaluate(It.IsAny<MatchScoringContext>()))
            .Returns(new ScoringContribution(25, "Custom Bonus Rule"));

        using var uow = new UnitOfWork(db);
        var service = new RecommendationService(
            uow,
            matchServiceMock.Object,
            CreateDefaultMatchRules().Append(extraRule.Object),
            CreateDefaultTeamRules());

        var recs = (await service.GetMatchRecommendationsAsync(userId)).ToList();
        recs.Should().ContainSingle();
        recs[0].MatchReasons.Should().Contain("Custom Bonus Rule");
        recs[0].MatchScore.Should().Be(40); // 15 (null skill) + 25 (custom bonus)

        (await Assert.ThrowsAsync<NotFoundException>(() => service.GetMatchRecommendationsAsync(Guid.NewGuid())))
            .ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.GetTeamRecommendationsAsync(Guid.NewGuid())))
            .ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);

        var quick = await service.QuickMatchAsync(userId, new QuickMatchRequestDto { SportType = "NotMatching" });
        quick.Should().BeNull();
    }

    [Fact]
    public async Task RecommendationService_EnforcesTop10ClampDedupeEmptyEarlyReturnNullPlayersAndQuickMatchBranches()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Username = "u", Email = "u@t.com", PreferredSports = "[\"Cầu lông\"]" });
        // Intentionally do NOT add otherUserId to verify "Unknown Creator"/"Unknown Member" fallback!

        var inactiveTeam = new Team { Name = "Inactive", CreatorId = otherUserId, Status = "INACTIVE" };
        db.Teams.Add(inactiveTeam);

        // 12 active candidate teams (> 10) to verify Take(10) and scoring-before-mapping optimization
        var activeTeams = Enumerable.Range(1, 12).Select(i => new Team
        {
            Name = $"Team {i}",
            SportType = i == 1 ? "Cầu lông" : "Tennis",
            CreatorId = otherUserId,
            Status = "ACTIVE"
        }).ToList();
        db.Teams.AddRange(activeTeams);
        db.TeamMembers.Add(new TeamMember { TeamId = activeTeams[0].Id, UserId = otherUserId, Role = "CAPTAIN", Status = "APPROVED" });
        await db.SaveChangesAsync();

        // 12 matches (> 10), including null BookingId & null Players
        var matches12 = Enumerable.Range(1, 12).Select(i => new MatchDto
        {
            Id = Guid.NewGuid(),
            HostId = otherUserId,
            BookingId = null,
            Title = i == 1 ? "Cầu lông VIP" : $"Match {i}",
            SkillLevel = "OPEN",
            VenueName = i == 2 ? "Sân Tennis Quận 1" : "Sân A",
            MaxPlayers = 6,
            CurrentPlayers = i == 2 ? 1 : 4,
            Players = null!
        }).ToList();

        var matchServiceMock = new Mock<IMatchService>();
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(matches12);

        // Rules returning > 100 total, duplicate reason, and null Reasons collection (testing safety fix #1)
        var overflowRule1 = new Mock<IMatchScoringRule>();
        overflowRule1.Setup(r => r.Evaluate(It.IsAny<MatchScoringContext>()))
            .Returns(new ScoringContribution(70, "Duplicate Reason"));
        var overflowRule2 = new Mock<IMatchScoringRule>();
        overflowRule2.Setup(r => r.Evaluate(It.IsAny<MatchScoringContext>()))
            .Returns(new ScoringContribution(50, "Duplicate Reason"));
        var nullReasonsRule = new Mock<IMatchScoringRule>();
        nullReasonsRule.Setup(r => r.Evaluate(It.IsAny<MatchScoringContext>()))
            .Returns(new ScoringContribution(5, (IReadOnlyList<string>)null!));

        using var innerUow = new UnitOfWork(db);
        var countingUow = new CountingUnitOfWork(innerUow);
        var service = new RecommendationService(
            countingUow,
            matchServiceMock.Object,
            new[] { overflowRule1.Object, overflowRule2.Object, nullReasonsRule.Object },
            CreateDefaultTeamRules());

        var matchRecs = (await service.GetMatchRecommendationsAsync(userId)).ToList();
        matchRecs.Should().HaveCount(10);
        matchRecs.Should().OnlyContain(r => r.MatchScore == 100);
        matchRecs[0].MatchReasons.Should().ContainSingle().Which.Should().Be("Duplicate Reason");

        var teamRecs = (await service.GetTeamRecommendationsAsync(userId)).ToList();
        teamRecs.Should().HaveCount(10);
        teamRecs.Select(r => r.Team.Name).Should().NotContain("Inactive");
        teamRecs[0].Team.CreatorName.Should().Be("Unknown Creator");

        // Early return on empty match candidates: zero Booking/Court/Venue queries
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(Array.Empty<MatchDto>());
        var emptyMatchUow = new CountingUnitOfWork(innerUow);
        var emptyRecService = new RecommendationService(emptyMatchUow, matchServiceMock.Object, CreateDefaultMatchRules(), CreateDefaultTeamRules());
        (await emptyRecService.GetMatchRecommendationsAsync(userId)).Should().BeEmpty();
        emptyMatchUow.FindCalls<Booking>().Should().Be(0);
        emptyMatchUow.FindCalls<Venue>().Should().Be(0);

        // QuickMatch branches: null dto throws ArgumentNullException, venue sport match & OPEN skill
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.QuickMatchAsync(userId, null!));
        matchServiceMock.Setup(m => m.GetAllMatchesAsync("OPEN")).ReturnsAsync(matches12);
        var quick = await service.QuickMatchAsync(userId, new QuickMatchRequestDto { SportType = "Tennis", SkillLevel = "Nâng cao", PreferredLocation = "Quận 1" });
        quick.Should().NotBeNull();
        quick!.VenueName.Should().Be("Sân Tennis Quận 1");
    }

    [Fact]
    public void ServiceCollection_ResolvesProfileRecommendationAndAllRegisteredScoringRules()
    {
        var services = new ServiceCollection();
        services.AddScoped<IUnitOfWork>(_ => Mock.Of<IUnitOfWork>());
        services.AddScoped<IMatchService>(_ => Mock.Of<IMatchService>());
        services.AddScoped<IMatchScoringRule, MatchSportScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchSkillScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchLocationScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchHostTrustScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamSportScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamSkillScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamLocationScoringRule>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IRecommendationService, RecommendationService>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IUserProfileService>().Should().BeOfType<UserProfileService>();
        scope.ServiceProvider.GetRequiredService<IRecommendationService>().Should().BeOfType<RecommendationService>();
        scope.ServiceProvider.GetServices<IMatchScoringRule>().Should().HaveCount(4);
        scope.ServiceProvider.GetServices<ITeamScoringRule>().Should().HaveCount(3);
    }

    private sealed class CountingUnitOfWork : IUnitOfWork
    {
        private readonly IUnitOfWork _inner;
        private readonly Dictionary<Type, object> _repos = new();
        private readonly Dictionary<Type, int> _getByIdCounts = new();
        private readonly Dictionary<Type, int> _findCounts = new();

        public CountingUnitOfWork(IUnitOfWork inner) => _inner = inner;

        public int GetByIdCalls<T>() => _getByIdCounts.TryGetValue(typeof(T), out var count) ? count : 0;
        public int FindCalls<T>() => _findCounts.TryGetValue(typeof(T), out var count) ? count : 0;

        public IGenericRepository<T> Repository<T>() where T : class => GetOrCreateCountingRepo<T>();
        public IReadRepository<T> ReadRepository<T>() where T : class => GetOrCreateCountingRepo<T>();
        public IWriteRepository<T> WriteRepository<T>() where T : class => GetOrCreateCountingRepo<T>();

        private CountingRepository<T> GetOrCreateCountingRepo<T>() where T : class
        {
            if (_repos.TryGetValue(typeof(T), out var existing))
            {
                return (CountingRepository<T>)existing;
            }

            var repo = new CountingRepository<T>(_inner.Repository<T>(),
                () => _getByIdCounts[typeof(T)] = GetByIdCalls<T>() + 1,
                () => _findCounts[typeof(T)] = FindCalls<T>() + 1);
            _repos[typeof(T)] = repo;
            return repo;
        }

        public IKeyedRepository<T, TKey> KeyedRepository<T, TKey>()
            where T : class
            where TKey : notnull => _inner.KeyedRepository<T, TKey>();

        public Task<int> CompleteAsync() => _inner.CompleteAsync();
        public Task BeginTransactionAsync() => _inner.BeginTransactionAsync();
        public Task AcquireAppLockAsync(string resourceName, int timeoutMs = 10000) => _inner.AcquireAppLockAsync(resourceName, timeoutMs);
        public Task CommitTransactionAsync() => _inner.CommitTransactionAsync();
        public Task RollbackTransactionAsync() => _inner.RollbackTransactionAsync();
        public void Dispose() => _inner.Dispose();
    }

    private sealed class CountingRepository<T> : IGenericRepository<T> where T : class
    {
        private readonly IGenericRepository<T> _inner;
        private readonly Action _onGetById;
        private readonly Action _onFind;

        public CountingRepository(IGenericRepository<T> inner, Action onGetById, Action onFind)
        {
            _inner = inner;
            _onGetById = onGetById;
            _onFind = onFind;
        }

        public async Task<T?> GetByIdAsync(Guid id)
        {
            _onGetById();
            return await _inner.GetByIdAsync(id);
        }

        public Task<IEnumerable<T>> GetAllAsync() => _inner.GetAllAsync();

        public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        {
            _onFind();
            return await _inner.FindAsync(predicate);
        }

        public Task<int> CountAsync(Expression<Func<T, bool>> predicate) => _inner.CountAsync(predicate);
        public Task AddAsync(T entity) => _inner.AddAsync(entity);
        public Task AddRangeAsync(IEnumerable<T> entities) => _inner.AddRangeAsync(entities);
        public void Update(T entity) => _inner.Update(entity);
        public void Remove(T entity) => _inner.Remove(entity);
        public void RemoveRange(IEnumerable<T> entities) => _inner.RemoveRange(entities);
    }
}
