using BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente;

namespace BankMore.ContaCorrente.Domain.Repositories;

public interface IMovimentoRepository
{
    Task AdicionarAsync(Movimento movimento);
    Task<List<Movimento>> ObterPorContaAsync(string idContaCorrente);
    Task<List<Movimento>> ObterPorPeriodoAsync(string idContaCorrente, DateTime inicio, DateTime fim);
    Task<decimal> CalcularSaldoAsync(string idContaCorrente);
}
