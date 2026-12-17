using FluentAssertions;
using SportConnect.Core.Constants;
using SportConnect.Infrastructure.Services;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.UnitTests.Wave1;

public class JsonLocalizationServiceTests
{
    private static ILocalizationService CreateService() => new JsonLocalizationService();

    [Fact]
    public void GetMessage_TranslatesByErrorCode_ForVietnameseAndEnglish()
    {
        var localizer = CreateService();

        localizer.GetMessage(ErrorCodes.AuthInvalidCredentials, "vi").Should().Be("Tài khoản hoặc mật khẩu không đúng.");
        localizer.GetMessage(ErrorCodes.AuthInvalidCredentials, "en-US").Should().Be("Invalid username/email or password.");
        localizer.GetMessage(ErrorCodes.BookingSlotUnavailable, "vi").Should().Be("Khung giờ đã chọn không còn trống.");
        localizer.GetMessage(ErrorCodes.BookingSlotUnavailable, "en").Should().Be("The selected time slot is no longer available.");
    }

    [Fact]
    public void GetMessage_TranslatesBidirectionallyByRawText_AndSupportsSystemMessages()
    {
        var localizer = CreateService();

        // Raw EN -> VI
        localizer.GetMessage("Invalid username/email or password.", null).Should().Be("Tài khoản hoặc mật khẩu không đúng.");
        // Raw VI -> EN
        localizer.GetMessage("Mật khẩu cũ không chính xác.", "en").Should().Be("Incorrect old password.");
        // System message key
        localizer.GetMessage(SystemMessageKeys.BookingCreated, "vi").Should().Be("Đặt lịch thành công!");
        localizer.GetMessage(SystemMessageKeys.BookingCreated, "en").Should().Be("Booking created successfully!");
    }

    [Fact]
    public void GetMessage_FallsBackToProvidedFallbackOrInput_WhenKeyNotFound()
    {
        var localizer = CreateService();

        localizer.GetMessage("UNKNOWN_CODE", "en", "Fallback text").Should().Be("Fallback text");
        localizer.GetMessage("Custom unmapped error", "vi").Should().Be("Custom unmapped error");
    }

    [Fact]
    public void GetMessage_FormatsDynamicArguments_AndTrimsLanguageHeader()
    {
        var localizer = CreateService();

        localizer.GetMessage(ErrorCodes.OwnerVenueUnsupportedSportType, "vi", null, "Golf")
            .Should().Be("Cơ sở thể thao không hỗ trợ môn: Golf.");
        localizer.GetMessage(ErrorCodes.OwnerVenueUnsupportedSportType, " en-US", null, "Golf")
            .Should().Be("Venue does not support the sport type: Golf.");
    }
}
