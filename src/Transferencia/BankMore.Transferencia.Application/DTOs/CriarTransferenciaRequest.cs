namespace BankMore.Transferencia.Application.DTOs;

public class CriarTransferenciaRequest
{
    public string IdRequisicao { get; set; } = string.Empty;
    public string IdContaDestino { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}
