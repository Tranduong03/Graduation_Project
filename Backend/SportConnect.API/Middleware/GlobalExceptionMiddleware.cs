using System.Text.Json;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.API.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    ILocalizationService localizationService)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var acceptLanguage = context.Request.Headers["Accept-Language"].ToString();

        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning(ex, "App exception at {Path}: {Message}", context.Request.Path, ex.Message);
            var keyOrMessage = !string.IsNullOrWhiteSpace(ex.ErrorCode) ? ex.ErrorCode : ex.Message;
            var msg = ex.MessageArgs.Length > 0
                ? localizationService.GetMessage(keyOrMessage, acceptLanguage, ex.Message, ex.MessageArgs)
                : localizationService.GetMessage(keyOrMessage, acceptLanguage, ex.Message);
            await WriteJsonResponse(context, (int)ex.StatusCode,
                new { isSuccess = false, message = msg });
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Unauthorized access: {Path}", context.Request.Path);
            var msg = localizationService.GetMessage(ErrorCodes.CommonUnauthorized, acceptLanguage, "Bạn không có quyền truy cập.");
            await WriteJsonResponse(context, StatusCodes.Status401Unauthorized,
                new { isSuccess = false, message = msg });
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Resource not found: {Path}", context.Request.Path);
            var msg = localizationService.GetMessage(ex.Message, acceptLanguage, ex.Message);
            await WriteJsonResponse(context, StatusCodes.Status404NotFound,
                new { isSuccess = false, message = msg });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception at {Path}: {Message}", context.Request.Path, ex.Message);
            var msg = localizationService.GetMessage(ErrorCodes.CommonSystemError, acceptLanguage, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.");
            await WriteJsonResponse(context, StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = msg });
        }
    }

    private static async Task WriteJsonResponse(HttpContext context, int statusCode, object body)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        await context.Response.WriteAsync(json);
    }
}
