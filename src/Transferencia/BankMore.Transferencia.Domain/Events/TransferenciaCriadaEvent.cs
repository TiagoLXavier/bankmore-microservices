using BankMore.Shared.Core.Domain;

namespace BankMore.Transferencia.Domain.Events;

public record TransferenciaCriadaEvent(
    string IdTransferencia,
    string IdContaOrigem,
    string IdContaDestino,
    decimal Valor
) : IDomainEvent;
