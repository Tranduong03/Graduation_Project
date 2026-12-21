using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;

namespace SportConnect.Infrastructure.Services;

public class CloudinaryMediaStorageService : IMediaStorageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    };

    private static readonly Regex SafeFolderRegex = new("^[a-zA-Z0-9/_-]+$", RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly CloudinarySettings _settings;
    private readonly ILogger<CloudinaryMediaStorageService> _logger;

    public CloudinaryMediaStorageService(
        HttpClient httpClient,
        IOptions<CloudinarySettings> options,
        ILogger<CloudinaryMediaStorageService> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<MediaUploadResultDto> UploadImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        long fileSize,
        string? folder = null,
        CancellationToken cancellationToken = default)
    {
        if (fileStream == null || fileSize <= 0)
        {
            throw new BadRequestException("Vui lòng chọn tệp hình ảnh để tải lên.", ErrorCodes.MediaFileRequired);
        }

        if (fileSize > MaxFileSizeBytes)
        {
            throw new BadRequestException("Kích thước tệp vượt quá giới hạn cho phép (tối đa 5MB).", ErrorCodes.MediaFileTooLarge);
        }

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedExtensions.Contains(extension) ||
            string.IsNullOrWhiteSpace(contentType) ||
            !AllowedContentTypes.Contains(contentType))
        {
            throw new BadRequestException(
                "Định dạng tệp không hợp lệ. Chỉ chấp nhận ảnh JPG, JPEG, PNG, WEBP.",
                ErrorCodes.MediaInvalidFileType);
        }

        EnsureConfigured();

        var targetFolder = ResolveFolder(folder);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = ComputeSignature(targetFolder, timestamp, _settings.ApiSecret);

        using var form = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        var safeFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = $"upload{extension}";
        }

        form.Add(streamContent, "file", safeFileName);
        form.Add(new StringContent(_settings.ApiKey), "api_key");
        form.Add(new StringContent(timestamp), "timestamp");
        form.Add(new StringContent(targetFolder), "folder");
        form.Add(new StringContent(signature), "signature");

        var endpoint = $"https://api.cloudinary.com/v1_1/{Uri.EscapeDataString(_settings.CloudName)}/image/upload";
        using var response = await _httpClient.PostAsync(endpoint, form, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Cloudinary upload failed with status {StatusCode}: {ResponseBody}",
                (int)response.StatusCode,
                responseBody);
            throw new AppException("Tải tệp lên Cloudinary thất bại. Vui lòng thử lại sau.", HttpStatusCode.BadGateway, ErrorCodes.MediaUploadFailed);
        }

        using var doc = JsonDocument.Parse(responseBody);
        var root = doc.RootElement;

        var secureUrl = root.TryGetProperty("secure_url", out var urlEl) ? urlEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(secureUrl))
        {
            throw new AppException("Tải tệp lên Cloudinary thất bại. Thiếu URL trả về.", HttpStatusCode.BadGateway, ErrorCodes.MediaUploadFailed);
        }

        return new MediaUploadResultDto
        {
            Url = secureUrl,
            PublicId = root.TryGetProperty("public_id", out var pubIdEl) ? pubIdEl.GetString() ?? string.Empty : string.Empty,
            Format = root.TryGetProperty("format", out var fmtEl) ? fmtEl.GetString() : null,
            Bytes = root.TryGetProperty("bytes", out var bytesEl) && bytesEl.TryGetInt64(out var b) ? b : fileSize,
            Width = root.TryGetProperty("width", out var wEl) && wEl.TryGetInt32(out var w) ? w : 0,
            Height = root.TryGetProperty("height", out var hEl) && hEl.TryGetInt32(out var h) ? h : 0
        };
    }

    private void EnsureConfigured()
    {
        if (IsMissing(_settings.CloudName) || IsMissing(_settings.ApiKey) || IsMissing(_settings.ApiSecret))
        {
            throw new AppException(
                "Hệ thống chưa cấu hình dịch vụ lưu trữ Cloudinary.",
                HttpStatusCode.ServiceUnavailable,
                ErrorCodes.MediaNotConfigured);
        }
    }

    private static bool IsMissing(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

    private string ResolveFolder(string? folder)
    {
        var defaultFolder = string.IsNullOrWhiteSpace(_settings.DefaultFolder)
            ? "sportconnect"
            : _settings.DefaultFolder.Trim().Trim('/');

        if (string.IsNullOrWhiteSpace(folder))
        {
            return defaultFolder;
        }

        var trimmed = folder.Trim().Trim('/');
        if (trimmed.Contains("..", StringComparison.Ordinal) || !SafeFolderRegex.IsMatch(trimmed))
        {
            return defaultFolder;
        }

        return trimmed;
    }

    internal static string ComputeSignature(string folder, string timestamp, string apiSecret)
    {
        var raw = $"folder={folder}&timestamp={timestamp}{apiSecret}";
        var bytes = SHA1.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
