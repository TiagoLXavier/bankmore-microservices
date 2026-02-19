namespace BankMore.ContaCorrente.Domain.Repositories;

public interface IIdempotenciaRepository
{
    Task<string?> ObterResultadoAsync(string chaveIdempotencia);
    Task ArmazenarAsync(string chaveIdempotencia, string requisicao, string resultado, string status = "success");
    Task<bool> ExisteAsync(string chaveIdempotencia);
}
