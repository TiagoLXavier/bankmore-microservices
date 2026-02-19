namespace BankMore.Transferencia.Domain.Enums;

public enum StatusSaga
{
    Pending,
    Debited,
    Completed,
    Failed,
    Compensating,
    Compensated
}
