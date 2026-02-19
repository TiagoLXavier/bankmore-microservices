using BankMore.Shared.Core.Domain;

namespace BankMore.ContaCorrente.Domain.Events;

public record MovimentoRealizadoEvent(
    string IdMovimento,
    string IdContaCorrente,
    char TipoMovimento,
    decimal Valor,
    DateTime DataMovimento
) : IDomainEvent;
