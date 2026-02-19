namespace BankMore.Tarifas.Domain.Repositories;

public interface IIdempotenciaRepository
{
    Task<bool> ExisteAsync(string chaveIdempotencia);
    Task ArmazenarAsync(string chaveIdempotencia, string requisicao, string resultado, string status = "success");
    Task<string?> ObterResultadoAsync(string chaveIdempotencia);
}
