namespace SportConnect.Application.Interfaces.External;

public interface ILocalizationService
{
    string GetMessage(string keyOrMessage, string? language, string? fallback = null);
    string GetMessage(string keyOrMessage, string? language, string? fallback, params object?[] args);
}
