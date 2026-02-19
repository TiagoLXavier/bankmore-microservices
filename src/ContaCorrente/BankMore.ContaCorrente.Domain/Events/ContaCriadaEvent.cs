using BankMore.Shared.Core.Domain;

namespace BankMore.ContaCorrente.Domain.Events;

public record ContaCriadaEvent(
    string IdContaCorrente,
    int Numero,
    string Nome,
    DateTime DataCriacao
) : IDomainEvent;
