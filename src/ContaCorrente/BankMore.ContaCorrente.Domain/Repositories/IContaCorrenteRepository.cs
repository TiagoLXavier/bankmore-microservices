using ContaCorrenteAggregate = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;

namespace BankMore.ContaCorrente.Domain.Repositories;

public interface IContaCorrenteRepository
{
    Task<ContaCorrenteAggregate?> ObterPorIdAsync(string id);
    Task<ContaCorrenteAggregate?> ObterPorNumeroAsync(int numero);
    Task<ContaCorrenteAggregate?> ObterPorCpfAsync(string cpf);
    Task<int> AdicionarAsync(ContaCorrenteAggregate conta);
    Task AtualizarAsync(ContaCorrenteAggregate conta);
    Task<bool> ExisteAsync(string id);
    Task<int> GerarProximoNumeroAsync();
}
