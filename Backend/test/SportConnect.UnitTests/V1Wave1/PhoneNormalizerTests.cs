using FluentAssertions;
using SportConnect.Core.Utilities;

namespace SportConnect.UnitTests.V1Wave1;

public class PhoneNormalizerTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData(" 0912 345 678 ", "0912345678")]
    [InlineData("+84 912-345.678", "0912345678")]
    [InlineData("84912345678", "0912345678")]
    [InlineData("(0912) 345-678", "0912345678")]
    public void Normalize_ConvertsValidVietnameseFormatsToLeadingZero(string input, string expected)
    {
        PhoneNormalizer.Normalize(input).Should().Be(expected);
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_ReturnsNullForBlankInput(string? input)
    {
        PhoneNormalizer.Normalize(input).Should().BeNull();
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeFalse();
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("09123")]
    [InlineData("1234567890")]
    [InlineData("09123456789012")]
    public void IsValidVietnamPhone_RejectsMalformedNumbers(string input)
    {
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeFalse();
    }
}
