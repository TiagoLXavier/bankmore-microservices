using BankMore.Shared.Core;
using BankMore.Shared.Core.Domain;
using BankMore.Shared.Core.Exceptions;
using BankMore.Tarifas.Domain.Enums;
using BankMore.Tarifas.Domain.Events;

namespace BankMore.Tarifas.Domain.Aggregates.Tarifa;

public class Tarifa : AggregateRoot
{
    public string IdTarifa { get; private set; } = null!;
    public string IdContaCorrente { get; private set; } = null!;
    public string? IdTransferencia { get; private set; }
    public TipoTarifa Tipo { get; private set; }
    public decimal Valor { get; private set; }
    public DateTime DataHoraCriacao { get; private set; }
    public bool Cobrada { get; private set; }
    public DateTime? DataHoraCobranca { get; private set; }

    private Tarifa() { }

    public Tarifa(string idContaCorrente, string? idTransferencia, TipoTarifa tipo, decimal valor)
    {
        if (string.IsNullOrWhiteSpace(idContaCorrente))
            throw DomainException.InvalidValue("ID da conta corrente é obrigatório");

        if (valor <= 0)
            throw DomainException.InvalidValue("Valor da tarifa deve ser maior que zero");

        IdTarifa = Guid.NewGuid().ToString();
        IdContaCorrente = idContaCorrente;
        IdTransferencia = idTransferencia;
        Tipo = tipo;
        Valor = valor;
        DataHoraCriacao = DateTime.UtcNow;
        Cobrada = false;
    }

    public void MarcarComoCobrada()
    {
        if (Cobrada)
            throw new DomainException(ErrorCodes.INVALID_VALUE, "Tarifa já foi cobrada");

        Cobrada = true;
        DataHoraCobranca = DateTime.UtcNow;

        AddDomainEvent(new TarifaCobradaEvent(IdTarifa, IdContaCorrente, IdTransferencia ?? string.Empty, Valor, DataHoraCobranca.Value));
    }

    public static Tarifa CriarTarifaTransferencia(string idContaCorrente, string idTransferencia, decimal valorTarifa)
    {
        return new Tarifa(idContaCorrente, idTransferencia, TipoTarifa.Transferencia, valorTarifa);
    }

    public static Tarifa CriarTarifaSaque(string idContaCorrente, decimal valorTarifa)
    {
        return new Tarifa(idContaCorrente, null, TipoTarifa.Saque, valorTarifa);
    }

    protected override object GetId() => IdTarifa;
}
