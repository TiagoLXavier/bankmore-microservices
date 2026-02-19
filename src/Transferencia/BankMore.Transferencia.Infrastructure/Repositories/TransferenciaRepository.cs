using BankMore.Transferencia.Domain.Aggregates.Transferencia;
using BankMore.Transferencia.Domain.Repositories;
using BankMore.Transferencia.Infrastructure.Data;
using Dapper;

namespace BankMore.Transferencia.Infrastructure.Repositories;

public class TransferenciaRepository : ITransferenciaRepository
{
    private readonly UnitOfWork _unitOfWork;

    public TransferenciaRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<TransferenciaSaga?> ObterPorIdAsync(string id)
    {
        const string sql = @"
            SELECT IdTransferencia, IdRequisicao, IdContaCorrenteOrigem, IdContaCorrenteDestino, 
                   Valor, Status, EtapaAtual, Tentativas, DataHoraCriacao, 
                   DataHoraAtualizacao, Erro
            FROM TransferenciaSaga
            WHERE IdTransferencia = @Id";

        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<TransferenciaSaga>(
            sql,
            new { Id = id },
            _unitOfWork.Transaction);
    }

    public async Task<TransferenciaSaga?> ObterPorIdRequisicaoAsync(string idRequisicao)
    {
        if (string.IsNullOrEmpty(idRequisicao))
            return null;

        const string sql = @"
            SELECT IdTransferencia, IdRequisicao, IdContaCorrenteOrigem, IdContaCorrenteDestino, 
                   Valor, Status, EtapaAtual, Tentativas, DataHoraCriacao, 
                   DataHoraAtualizacao, Erro
            FROM TransferenciaSaga
            WHERE IdRequisicao = @IdRequisicao";

        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<TransferenciaSaga>(
            sql,
            new { IdRequisicao = idRequisicao },
            _unitOfWork.Transaction);
    }

    public async Task AdicionarAsync(TransferenciaSaga transferencia)
    {
        const string sql = @"
            INSERT INTO TransferenciaSaga 
            (IdTransferencia, IdRequisicao, IdContaCorrenteOrigem, IdContaCorrenteDestino, Valor, 
             Status, EtapaAtual, Tentativas, DataHoraCriacao, DataHoraAtualizacao, Erro)
            VALUES 
            (@IdTransferencia, @IdRequisicao, @IdContaCorrenteOrigem, @IdContaCorrenteDestino, @Valor, 
             @Status, @EtapaAtual, @Tentativas, @DataHoraCriacao, @DataHoraAtualizacao, @Erro)";

        await _unitOfWork.Connection.ExecuteAsync(sql, transferencia, _unitOfWork.Transaction);
    }

    public async Task AtualizarAsync(TransferenciaSaga transferencia)
    {
        const string sql = @"
            UPDATE TransferenciaSaga
            SET Status = @Status,
                EtapaAtual = @EtapaAtual,
                Tentativas = @Tentativas,
                DataHoraAtualizacao = @DataHoraAtualizacao,
                Erro = @Erro
            WHERE IdTransferencia = @IdTransferencia";

        await _unitOfWork.Connection.ExecuteAsync(sql, transferencia, _unitOfWork.Transaction);
    }

    public async Task<List<TransferenciaSaga>> ObterPorContaAsync(string idContaCorrente)
    {
        const string sql = @"
            SELECT IdTransferencia, IdRequisicao, IdContaCorrenteOrigem, IdContaCorrenteDestino, 
                   Valor, Status, EtapaAtual, Tentativas, DataHoraCriacao, 
                   DataHoraAtualizacao, Erro
            FROM TransferenciaSaga
            WHERE IdContaCorrenteOrigem = @IdConta 
               OR IdContaCorrenteDestino = @IdConta
            ORDER BY DataHoraCriacao DESC";

        var result = await _unitOfWork.Connection.QueryAsync<TransferenciaSaga>(
            sql,
            new { IdConta = idContaCorrente },
            _unitOfWork.Transaction);

        return result.ToList();
    }

    public async Task<List<TransferenciaSaga>> ObterPendentesAsync()
    {
        const string sql = @"
            SELECT IdTransferencia, IdRequisicao, IdContaCorrenteOrigem, IdContaCorrenteDestino, 
                   Valor, Status, EtapaAtual, Tentativas, DataHoraCriacao, 
                   DataHoraAtualizacao, Erro
            FROM TransferenciaSaga
            WHERE Status IN (0, 1)
            ORDER BY DataHoraCriacao ASC";

        var result = await _unitOfWork.Connection.QueryAsync<TransferenciaSaga>(
            sql,
            transaction: _unitOfWork.Transaction);

        return result.ToList();
    }
}
