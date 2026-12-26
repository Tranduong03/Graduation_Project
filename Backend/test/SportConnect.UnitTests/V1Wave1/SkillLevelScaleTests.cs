using FluentAssertions;
using SportConnect.Core.Constants;

namespace SportConnect.UnitTests.V1Wave1;

public class SkillLevelScaleTests
{
    [Fact]
    public void OrderedLevels_ContainsExactSevenLevelsInOrder()
    {
        SkillLevelScale.OrderedLevels.Should().Equal(
            "NEWBIE", "YẾU", "TB YẾU", "TB", "TB+", "TB Khá", "Khá");
    }

    [Theory]
    [InlineData("newbie", "NEWBIE")]
    [InlineData("  YẾU ", "YẾU")]
    [InlineData("yeu", "YẾU")]
    [InlineData("tb yếu", "TB YẾU")]
    [InlineData("tb yeu", "TB YẾU")]
    [InlineData("TB", "TB")]
    [InlineData("tb+", "TB+")]
    [InlineData("tb khá", "TB Khá")]
    [InlineData("tb kha", "TB Khá")]
    [InlineData("KHÁ", "Khá")]
    [InlineData("kha", "Khá")]
    public void NormalizeSingle_RecognizesAllSevenLevelsCaseInsensitively(string input, string expected)
    {
        SkillLevelScale.NormalizeSingle(input).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Chưa cập nhật")]
    [InlineData("Không rõ trình độ")]
    public void NormalizeSingle_ReturnsNullForUnrecognizedValues(string? input)
    {
        SkillLevelScale.NormalizeSingle(input).Should().BeNull();
    }

    [Fact]
    public void IsLevelAllowed_MatchesNormalizedLevelsAndHandlesCompoundStringsSafely()
    {
        SkillLevelScale.IsLevelAllowed("tb khá", "YẾU, TB Khá, Khá").Should().BeTrue();
        SkillLevelScale.IsLevelAllowed("TB", "TB+, TB Khá").Should().BeFalse();
        SkillLevelScale.IsLevelAllowed("Chưa cập nhật", "TB, TB+").Should().BeFalse();
        SkillLevelScale.ParseAllowedLevels("Nam: YẾU, TB Khá").Should().Equal("YẾU", "TB Khá");
    }
}
