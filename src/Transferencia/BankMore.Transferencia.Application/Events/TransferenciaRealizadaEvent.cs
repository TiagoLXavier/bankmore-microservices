namespace BankMore.Transferencia.Application.Events;

/// <summary>
/// Evento publicado no Kafka quando uma transferência é realizada
/// </summary>
public class TransferenciaRealizadaEvent
{
    public string IdTransferencia { get; set; } = string.Empty;
    public string IdContaOrigem { get; set; } = string.Empty;
    public string IdContaDestino { get; set; } = string.Empty;
    public decimal ValorTransferencia { get; set; }
    public DateTime DataTransferencia { get; set; }
    public string Status { get; set; } = string.Empty;
}
