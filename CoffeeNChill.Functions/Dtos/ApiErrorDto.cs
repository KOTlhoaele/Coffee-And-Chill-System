namespace CoffeeNChill.Functions.Dtos;

/// <summary>
/// Consistent error shape returned by every function in this project, so
/// that API consumers (and the Postman test suite) can rely on one format
/// regardless of which endpoint failed.
/// </summary>
public class ApiErrorDto
{
    public string Message { get; set; } = string.Empty;

    /// <summary>Field-level validation messages. Empty for non-validation errors.</summary>
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();

    public ApiErrorDto() { }

    public ApiErrorDto(string message) => Message = message;

    public ApiErrorDto(string message, IReadOnlyList<string> errors)
    {
        Message = message;
        Errors = errors;
    }
}
