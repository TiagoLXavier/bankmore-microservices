namespace BankMore.Shared.Core.Exceptions;

/// <summary>
/// Estrutura padronizada de resposta de erro
/// </summary>
public class ErrorResponse
{
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Path { get; set; } = string.Empty;
    public object? Details { get; set; }

    public static ErrorResponse Create(string errorCode, string message, string path, object? details = null)
    {
        return new ErrorResponse
        {
            ErrorCode = errorCode,
            Message = message,
            Path = path,
            Details = details,
            Timestamp = DateTime.UtcNow
        };
    }
}
