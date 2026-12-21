using SportConnect.Application.DTOs.Common;

namespace SportConnect.Application.Interfaces.External;

public interface IMediaStorageService
{
    Task<MediaUploadResultDto> UploadImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        long fileSize,
        string? folder = null,
        CancellationToken cancellationToken = default);
}
