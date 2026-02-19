using BankMore.Shared.Core.Domain;

namespace BankMore.ContaCorrente.Domain.Events;

public record ContaInativadaEvent(
    string IdContaCorrente,
    DateTime DataInativacao
) : IDomainEvent;
