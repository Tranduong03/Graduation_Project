using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.Interfaces.External;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;

namespace SportConnect.API.Controllers;

[Route("api/media")]
[Authorize]
public class MediaController : BaseApiController
{
    private readonly IMediaStorageService _mediaStorageService;

    public MediaController(IMediaStorageService mediaStorageService)
    {
        _mediaStorageService = mediaStorageService;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] string? folder = null,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            throw new BadRequestException("Vui lòng chọn tệp hình ảnh để tải lên.", ErrorCodes.MediaFileRequired);
        }

        await using var stream = file.OpenReadStream();
        var result = await _mediaStorageService.UploadImageAsync(
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            folder,
            cancellationToken);

        return OkResponse(result, "Tải hình ảnh lên thành công!");
    }
}
