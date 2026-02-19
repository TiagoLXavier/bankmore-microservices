namespace BankMore.Shared.Core.Exceptions;

/// <summary>
/// Códigos de erro padronizados do sistema BankMore
/// </summary>
public static class ErrorCodes
{
    // Conta Corrente - Documento e Autenticação
    public const string INVALID_DOCUMENT = "INVALID_DOCUMENT";
    public const string USER_UNAUTHORIZED = "USER_UNAUTHORIZED";
    public const string TOKEN_EXPIRED = "TOKEN_EXPIRED";
    public const string TOKEN_INVALID = "TOKEN_INVALID";

    // Conta Corrente - Validações
    public const string INVALID_ACCOUNT = "INVALID_ACCOUNT";
    public const string INACTIVE_ACCOUNT = "INACTIVE_ACCOUNT";
    public const string INVALID_VALUE = "INVALID_VALUE";
    public const string INVALID_TYPE = "INVALID_TYPE";
    public const string INVALID_PASSWORD = "INVALID_PASSWORD";

    // Conta Corrente - Conflitos
    public const string ACCOUNT_ALREADY_EXISTS = "ACCOUNT_ALREADY_EXISTS";
    public const string DUPLICATE_REQUEST = "DUPLICATE_REQUEST";

    // Transferência
    public const string TRANSFER_FAILED = "TRANSFER_FAILED";
    public const string SAME_ACCOUNT_TRANSFER = "SAME_ACCOUNT_TRANSFER";
    public const string INSUFFICIENT_BALANCE = "INSUFFICIENT_BALANCE";
    public const string COMPENSATION_FAILED = "COMPENSATION_FAILED";

    // Genéricos
    public const string INTERNAL_SERVER_ERROR = "INTERNAL_SERVER_ERROR";
    public const string SERVICE_UNAVAILABLE = "SERVICE_UNAVAILABLE";
    public const string VALIDATION_ERROR = "VALIDATION_ERROR";
}
