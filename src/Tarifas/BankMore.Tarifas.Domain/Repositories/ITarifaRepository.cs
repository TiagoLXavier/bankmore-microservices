using BankMore.Shared.Core.Data;

namespace BankMore.Tarifas.Domain.Repositories;

public interface ITarifaRepository
{
    void SetUnitOfWork(IUnitOfWork unitOfWork);
    Task AdicionarAsync(Aggregates.Tarifa.Tarifa tarifa);
    Task<Aggregates.Tarifa.Tarifa?> ObterPorIdAsync(string id);
    Task<List<Aggregates.Tarifa.Tarifa>> ObterPorContaAsync(string idContaCorrente);
    Task<Aggregates.Tarifa.Tarifa?> ObterPorTransferenciaAsync(string idTransferencia);
    Task AtualizarAsync(Aggregates.Tarifa.Tarifa tarifa);
}
