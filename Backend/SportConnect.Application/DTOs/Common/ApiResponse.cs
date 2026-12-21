using System.Text.Json.Serialization;

namespace SportConnect.Application.DTOs.Common;

public class ApiResponse
{
    public bool IsSuccess { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; init; }

    public static ApiResponse Ok(string? message = null) =>
        new() { IsSuccess = true, Message = message };

    public static ApiResponse Fail(string message) =>
        new() { IsSuccess = false, Message = message };
}

public class ApiResponse<T> : ApiResponse
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new() { IsSuccess = true, Data = data, Message = message };
}
