namespace BankMore.Transferencia.Application.Services;

public interface IContaCorrenteService
{
    Task<bool> DebitarAsync(string idConta, decimal valor, string descricao, CancellationToken cancellationToken = default);
    Task<bool> CreditarAsync(string idConta, decimal valor, string descricao, CancellationToken cancellationToken = default);
    Task<ContaValidationResult> ValidarContaAsync(string idConta, CancellationToken cancellationToken = default);
}

public class ContaValidationResult
{
    public bool Existe { get; set; }
    public bool Ativa { get; set; }
    public string Mensagem { get; set; } = string.Empty;
}
