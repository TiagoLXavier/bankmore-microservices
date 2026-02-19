namespace BankMore.ContaCorrente.Application.DTOs;

public class RealizarMovimentoRequest
{
    public string IdRequisicao { get; set; } = string.Empty;
    public int? NumeroConta { get; set; }
    public char TipoMovimento { get; set; }
    public decimal Valor { get; set; }
}
