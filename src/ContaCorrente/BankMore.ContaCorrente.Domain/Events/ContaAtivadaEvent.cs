using BankMore.Shared.Core.Domain;

namespace BankMore.ContaCorrente.Domain.Events;

public record ContaAtivadaEvent(
    string IdContaCorrente,
    int Numero,
    DateTime DataAtivacao
) : IDomainEvent;
