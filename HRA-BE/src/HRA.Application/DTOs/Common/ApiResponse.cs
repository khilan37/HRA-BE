namespace HRA.Application.DTOs.Common;

/// <summary>
/// Standard API response envelope for consistency.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ApiResponse<T> Ok(T data, string message = "Success")
        => new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string error)
        => new() { Success = false, Message = error, Errors = new List<string> { error } };

    public static ApiResponse<T> Fail(List<string> errors)
        => new() { Success = false, Message = "Validation failed", Errors = errors };
}
