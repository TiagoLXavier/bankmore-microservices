namespace BankMore.Shared.Core.Exceptions;

public class DomainException : Exception
{
    public string ErrorCode { get; }
    public object? Details { get; }

    public DomainException(string errorCode, string message, object? details = null)
        : base(message)
    {
        ErrorCode = errorCode;
        Details = details;
    }

    public DomainException(string errorCode, string message, Exception innerException, object? details = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        Details = details;
    }

    // Factory methods para códigos comuns
    public static DomainException InvalidDocument(string message = "CPF informado é inválido")
        => new(ErrorCodes.INVALID_DOCUMENT, message);

    public static DomainException InvalidAccount(string message = "Conta corrente não encontrada")
        => new(ErrorCodes.INVALID_ACCOUNT, message);

    public static DomainException InactiveAccount(string message = "Conta corrente está inativa")
        => new(ErrorCodes.INACTIVE_ACCOUNT, message);

    public static DomainException InvalidValue(string message = "Valor inválido")
        => new(ErrorCodes.INVALID_VALUE, message);

    public static DomainException InvalidType(string message = "Tipo de movimentação inválido")
        => new(ErrorCodes.INVALID_TYPE, message);
}
