using BankMore.Shared.Core.Domain;

namespace BankMore.Tarifas.Domain.Events;

public record TarifaCobradaEvent(
    string IdTarifa,
    string IdContaCorrente,
    string IdTransferencia,
    decimal Valor,
    DateTime DataHora
) : IDomainEvent;
