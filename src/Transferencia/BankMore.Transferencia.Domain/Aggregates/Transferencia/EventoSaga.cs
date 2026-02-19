using BankMore.Shared.Core.Domain;
using BankMore.Transferencia.Domain.Enums;

namespace BankMore.Transferencia.Domain.Aggregates.Transferencia;

public class EventoSaga : Entity
{
    public string Id { get; private set; } = null!;
    public string IdTransferencia { get; private set; } = null!;
    public TipoEventoSaga Tipo { get; private set; }
    public string Descricao { get; private set; } = null!;
    public DateTime DataHora { get; private set; }

    private EventoSaga() { }

    internal static EventoSaga Criar(string idTransferencia, TipoEventoSaga tipo, string descricao)
    {
        return new EventoSaga
        {
            Id = Guid.NewGuid().ToString(),
            IdTransferencia = idTransferencia,
            Tipo = tipo,
            Descricao = descricao,
            DataHora = DateTime.UtcNow
        };
    }

    protected override object GetId() => Id;
}
