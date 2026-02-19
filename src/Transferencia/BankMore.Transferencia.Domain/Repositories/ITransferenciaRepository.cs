using BankMore.Transferencia.Domain.Aggregates.Transferencia;

namespace BankMore.Transferencia.Domain.Repositories;

public interface ITransferenciaRepository
{
    Task<TransferenciaSaga?> ObterPorIdAsync(string id);
    Task<TransferenciaSaga?> ObterPorIdRequisicaoAsync(string idRequisicao);
    Task AdicionarAsync(TransferenciaSaga transferencia);
    Task AtualizarAsync(TransferenciaSaga transferencia);
    Task<List<TransferenciaSaga>> ObterPorContaAsync(string idContaCorrente);
    Task<List<TransferenciaSaga>> ObterPendentesAsync();
}
