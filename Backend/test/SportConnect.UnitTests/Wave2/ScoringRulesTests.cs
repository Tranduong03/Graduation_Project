using FluentAssertions;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Services.Scoring;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.UnitTests.Wave2;

public class ScoringRulesTests
{
    [Theory]
    [InlineData("[\"Cầu lông\", \"Tennis\"]", new[] { "Cầu lông", "Tennis" })]
    [InlineData("Pickleball, Bóng đá", new[] { "Pickleball", "Bóng đá" })]
    [InlineData(null, new string[0])]
    [InlineData("", new string[0])]
    public void UserPreferenceParser_ParseJsonList_HandlesJsonAndCommaSeparatedFallbacks(string? raw, string[] expected)
    {
        UserPreferenceParser.ParseJsonList(raw).Should().Equal(expected);
    }

    [Theory]
    [InlineData(null, "OPEN")]
    [InlineData("", "OPEN")]
    [InlineData("Cầu lông - Mới chơi", "BEGINNER")]
    [InlineData("Trung bình khá", "INTERMEDIATE")]
    [InlineData("Nâng cao / Giỏi", "ADVANCED")]
    [InlineData("Giao lưu vui vẻ", "OPEN")]
    public void UserPreferenceParser_ExtractSkillLevel_NormalizesVietnameseAndEnglishLevels(string? raw, string expected)
    {
        UserPreferenceParser.ExtractSkillLevel(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("10 Nguyễn Thị Thập, Quận 7, TP.HCM", "Quận 7")]
    [InlineData("25 Võ Văn Tần, Q.3, TP.HCM", "Q.3")]
    [InlineData("Đường Số 1, Huyện Bình Chánh, TP.HCM", "Huyện Bình Chánh")]
    [InlineData("Phường 1, Thị xã Bến Cát, Bình Dương", "Thị xã Bến Cát")]
    [InlineData("Sân Không Dấu Phẩy", "")]
    [InlineData("", "")]
    public void UserPreferenceParser_ExtractDistrict_ExtractsExpectedVietnameseUnit(string address, string expected)
    {
        UserPreferenceParser.ExtractDistrict(address).Should().Be(expected);
    }

    [Fact]
    public void MatchScoringRules_EvaluateIndividualRulesWithExpectedPointsAndReasons()
    {
        var user = new User { SportsLevel = "Cầu lông - Trung bình", TrustScore = 90 };
        var hostHigh = new User { TrustScore = 98.0 };
        var hostLow = new User { TrustScore = 80.0 };
        var venueMatched = new Venue { Address = "10 Lê Lợi, Quận 1, TP.HCM", SportTypes = new List<string> { "Cầu lông" } };
        var venueDistrictOnly = new Venue { Address = "20 Phan Văn Trị, Quận Gò Vấp, TP.HCM", SportTypes = new List<string> { "Bóng đá" } };

        IMatchScoringRule sportRule = new MatchSportScoringRule();
        IMatchScoringRule skillRule = new MatchSkillScoringRule();
        IMatchScoringRule locationRule = new MatchLocationScoringRule();
        IMatchScoringRule hostTrustRule = new MatchHostTrustScoringRule();

        // 1. Sport rule: +40 venue sport vs +30 title fallback
        var sportVenueHit = sportRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { Title = "Cầu lông tối" },
            Venue = venueMatched,
            UserSports = new[] { "Cầu lông" },
            UserLocations = Array.Empty<string>()
        });
        sportVenueHit.Score.Should().Be(40);
        sportVenueHit.Reasons.Should().ContainSingle().Which.Should().Be("Môn thể thao yêu thích: Cầu lông");

        var sportTitleHit = sportRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { Title = "Đánh Cầu lông giao lưu" },
            Venue = venueDistrictOnly,
            UserSports = new[] { "Cầu lông" },
            UserLocations = Array.Empty<string>()
        });
        sportTitleHit.Score.Should().Be(30);
        sportTitleHit.Reasons.Should().ContainSingle().Which.Should().Be("Tiêu đề kèo chứa môn thể thao ưu thích: Cầu lông");

        // 2. Skill rule: +30 exact, +20 ALL/OPEN when user != OPEN, +10 diff, +15 null
        skillRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { SkillLevel = "INTERMEDIATE" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(30);

        var openMatchHit = skillRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { SkillLevel = "ALL" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        });
        openMatchHit.Score.Should().Be(20);
        openMatchHit.Reasons.Should().Contain("Kèo giao lưu mọi trình độ");

        skillRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { SkillLevel = "ADVANCED" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(10);

        skillRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto { SkillLevel = null },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(15);

        // 3. Location rule: +20 preference match, +10 district fallback
        locationRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto(),
            Venue = venueMatched,
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Quận 1" }
        }).Score.Should().Be(20);

        var districtHit = locationRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto(),
            Venue = venueDistrictOnly,
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Quận 7" }
        });
        districtHit.Score.Should().Be(10);
        districtHit.Reasons.Should().Contain("Địa điểm: Quận Gò Vấp");

        // 4. Host trust rule: TrustScore * 0.1 + star reason if >= 96
        var highTrust = hostTrustRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto(),
            Host = hostHigh,
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        });
        highTrust.Score.Should().BeApproximately(9.8, 0.001);
        highTrust.Reasons.Should().Contain("Người tổ chức uy tín cao ⭐");

        var lowTrust = hostTrustRule.Evaluate(new MatchScoringContext
        {
            CurrentUser = user,
            Match = new MatchDto(),
            Host = hostLow,
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        });
        lowTrust.Score.Should().BeApproximately(8.0, 0.001);
        lowTrust.Reasons.Should().BeEmpty();
    }

    [Fact]
    public void TeamScoringRules_EvaluateIndividualRulesWithExpectedPointsAndReasons()
    {
        var user = new User { SportsLevel = "Trung bình" };
        ITeamScoringRule sportRule = new TeamSportScoringRule();
        ITeamScoringRule skillRule = new TeamSkillScoringRule();
        ITeamScoringRule locationRule = new TeamLocationScoringRule();

        // Sport rule: +45 matched, +20 baseline when user has no sports
        sportRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { SportType = "Pickleball" },
            UserSports = new[] { "Pickleball" },
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(45);

        var noPrefSport = sportRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { SportType = "Pickleball" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        });
        noPrefSport.Score.Should().Be(20);
        noPrefSport.Reasons.Should().BeEmpty();

        // Skill rule: +30 matched, +15 mismatch or empty
        skillRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { SkillLevel = "INTERMEDIATE" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(30);

        skillRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { SkillLevel = "ADVANCED" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(15);

        skillRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { SkillLevel = null },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(15);

        // Location rule: +25 match, +10 mismatch or null
        locationRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { Location = "TP Thủ Đức" },
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Thủ Đức" }
        }).Score.Should().Be(25);

        locationRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { Location = "Quận 1" },
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Thủ Đức" }
        }).Score.Should().Be(10);

        var emptyLoc = locationRule.Evaluate(new TeamScoringContext
        {
            CurrentUser = user,
            Team = new Team { Location = null },
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Thủ Đức" }
        });
        emptyLoc.Score.Should().Be(10);
        emptyLoc.Reasons.Should().BeEmpty();
    }

    [Fact]
    public void UserPreferenceParser_And_ScoringRules_HandleNullMissingAndBoundaryEdgeCases()
    {
        Assert.Throws<ArgumentNullException>(() => UserPreferenceParser.ResolveBaseSports(null!));
        Assert.Throws<ArgumentNullException>(() => UserPreferenceParser.ResolveLocations(null!));
        UserPreferenceParser.ParseJsonList("null").Should().BeEmpty();

        var parsedUser = new User { SportsLevel = "- Trung bình", FavPosition = "Quận 5" };
        UserPreferenceParser.ResolveBaseSports(parsedUser).Should().BeEmpty();
        UserPreferenceParser.ResolveLocations(parsedUser).Should().Equal("Quận 5");

        // Null venue / null host / exact 96.0 trust boundary / OPEN + null user fallback
        new MatchSportScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = parsedUser,
            Match = new MatchDto { Title = "No sport" },
            Venue = null,
            UserSports = new[] { "Tennis" },
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(0);

        new MatchSkillScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = new User { SportsLevel = null },
            Match = new MatchDto { SkillLevel = "OPEN" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(30);

        new MatchSkillScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = new User { SportsLevel = "Beginner" },
            Match = new MatchDto { SkillLevel = "OPEN" },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(20);

        new MatchLocationScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = parsedUser,
            Match = new MatchDto(),
            Venue = null,
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "Quận 5" }
        }).Score.Should().Be(0);

        new MatchHostTrustScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = parsedUser,
            Match = new MatchDto(),
            Host = null,
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(0);

        var boundaryTrust = new MatchHostTrustScoringRule().Evaluate(new MatchScoringContext
        {
            CurrentUser = parsedUser,
            Match = new MatchDto(),
            Host = new User { TrustScore = 96.0 },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        });
        boundaryTrust.Score.Should().BeApproximately(9.6, 0.001);
        boundaryTrust.Reasons.Should().Contain("Người tổ chức uy tín cao ⭐");

        // Team rules: null SportType -> 0 even when UserSports is empty; unmatched sport -> 0; reverse location Contains
        new TeamSportScoringRule().Evaluate(new TeamScoringContext
        {
            CurrentUser = parsedUser,
            Team = new Team { SportType = null },
            UserSports = Array.Empty<string>(),
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(0);

        new TeamSportScoringRule().Evaluate(new TeamScoringContext
        {
            CurrentUser = parsedUser,
            Team = new Team { SportType = "Bóng đá" },
            UserSports = new[] { "Tennis" },
            UserLocations = Array.Empty<string>()
        }).Score.Should().Be(0);

        new TeamLocationScoringRule().Evaluate(new TeamScoringContext
        {
            CurrentUser = parsedUser,
            Team = new Team { Location = "Quận 1" },
            UserSports = Array.Empty<string>(),
            UserLocations = new[] { "TP.HCM - Quận 1" }
        }).Score.Should().Be(25);
    }
}
