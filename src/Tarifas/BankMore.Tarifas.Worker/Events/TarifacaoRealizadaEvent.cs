namespace BankMore.Tarifas.Worker.Events;

/// <summary>
/// Evento publicado no Kafka quando uma tarifa é criada e deve ser debitada na conta corrente
/// </summary>
public class TarifacaoRealizadaEvent
{
    public string IdTarifa { get; set; } = string.Empty;
    public string IdContaCorrente { get; set; } = string.Empty;
    public decimal ValorTarifado { get; set; }
    public DateTime DataHoraTarifacao { get; set; }
    public string TipoTarifa { get; set; } = string.Empty;
    public string? IdTransferencia { get; set; }
}
