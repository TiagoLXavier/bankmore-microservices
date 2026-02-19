using BankMore.Shared.Core.Domain;

namespace BankMore.Transferencia.Domain.Events;

public record TransferenciaFalhouEvent(
    string IdTransferencia,
    string Erro
) : IDomainEvent;
