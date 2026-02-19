namespace BankMore.ContaCorrente.Application.DTOs;

public class ConsultarSaldoResponse
{
    public int NumeroConta { get; set; }
    public string NomeTitular { get; set; } = string.Empty;
    public DateTime DataHoraConsulta { get; set; }
    public decimal Saldo { get; set; }
}
