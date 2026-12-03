namespace SportConnect.Application.Interfaces;

public interface ILocalizationService
{
    string GetMessage(string keyOrMessage, string? language, string? fallback = null);
    string GetMessage(string keyOrMessage, string? language, string? fallback, params object?[] args);
}
