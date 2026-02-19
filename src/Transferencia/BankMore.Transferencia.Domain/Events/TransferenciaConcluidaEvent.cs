using BankMore.Shared.Core.Domain;

namespace BankMore.Transferencia.Domain.Events;

public record TransferenciaConcluidaEvent(
    string IdTransferencia,
    DateTime DataConclusao
) : IDomainEvent;
