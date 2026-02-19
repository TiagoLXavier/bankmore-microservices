namespace BankMore.Transferencia.Application.DTOs;

public class ConsultarTransferenciaResponse
{
    public string IdTransferencia { get; set; } = string.Empty;
    public string IdContaOrigem { get; set; } = string.Empty;
    public string IdContaDestino { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime DataHoraCriacao { get; set; }
    public string? Erro { get; set; }
}
