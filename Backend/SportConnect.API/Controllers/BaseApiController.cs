using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Common;

namespace SportConnect.API.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected Guid? TryGetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    protected Guid GetUserId()
    {
        return TryGetUserId()
            ?? throw new UnauthorizedAccessException("User not found or invalid token.");
    }

    protected IActionResult OkResponse<T>(T data, string? message = null) =>
        Ok(ApiResponse<T>.Ok(data, message));

    protected IActionResult OkMessage(string? message = null) =>
        Ok(ApiResponse.Ok(message));

    protected IActionResult FailBadRequest(string message) =>
        BadRequest(ApiResponse.Fail(message));

    protected IActionResult FailNotFound(string message) =>
        NotFound(ApiResponse.Fail(message));
}
