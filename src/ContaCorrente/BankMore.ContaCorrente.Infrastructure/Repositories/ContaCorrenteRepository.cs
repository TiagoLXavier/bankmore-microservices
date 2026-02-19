using BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.ContaCorrente.Infrastructure.Data;
using Dapper;
using System.Data;

namespace BankMore.ContaCorrente.Infrastructure.Repositories;

public class ContaCorrenteRepository : IContaCorrenteRepository
{
    private readonly UnitOfWork _unitOfWork;

    public ContaCorrenteRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Domain.Aggregates.ContaCorrente.ContaCorrente?> ObterPorIdAsync(string id)
    {
        const string sql = @"
            SELECT IdContaCorrente, Numero, Cpf, Nome, Ativo, Saldo, SenhaHash, Salt, DataCriacao, DataAtualizacao
            FROM ContaCorrente
            WHERE IdContaCorrente = @Id";

        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<Domain.Aggregates.ContaCorrente.ContaCorrente>(
            sql,
            new { Id = id },
            _unitOfWork.Transaction);
    }

    public async Task<Domain.Aggregates.ContaCorrente.ContaCorrente?> ObterPorNumeroAsync(int numero)
    {
        const string sql = @"
            SELECT IdContaCorrente, Numero, Cpf, Nome, Ativo, Saldo, SenhaHash, Salt, DataCriacao, DataAtualizacao
            FROM ContaCorrente
            WHERE Numero = @Numero";

        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<Domain.Aggregates.ContaCorrente.ContaCorrente>(
            sql,
            new { Numero = numero },
            _unitOfWork.Transaction);
    }

    public async Task<Domain.Aggregates.ContaCorrente.ContaCorrente?> ObterPorCpfAsync(string cpf)
    {
        const string sql = @"
            SELECT IdContaCorrente, Numero, Cpf, Nome, Ativo, Saldo, SenhaHash, Salt, DataCriacao, DataAtualizacao
            FROM ContaCorrente
            WHERE Cpf = @Cpf";

        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<Domain.Aggregates.ContaCorrente.ContaCorrente>(
            sql,
            new { Cpf = cpf },
            _unitOfWork.Transaction);
    }

    public async Task<int> AdicionarAsync(Domain.Aggregates.ContaCorrente.ContaCorrente conta)
    {
        const string sql = @"
            INSERT INTO ContaCorrente 
            (IdContaCorrente, Numero, Cpf, Nome, Ativo, Saldo, SenhaHash, Salt, DataCriacao, DataAtualizacao)
            VALUES 
            (@IdContaCorrente, @Numero, @Cpf, @Nome, @Ativo, @Saldo, @SenhaHash, @Salt, @DataCriacao, @DataAtualizacao)";

        return await _unitOfWork.Connection.ExecuteAsync(sql, conta, _unitOfWork.Transaction);
    }

    public async Task AtualizarAsync(Domain.Aggregates.ContaCorrente.ContaCorrente conta)
    {
        const string sql = @"
            UPDATE ContaCorrente
            SET Nome = @Nome, 
                Ativo = @Ativo,
                Saldo = @Saldo,
                SenhaHash = @SenhaHash, 
                Salt = @Salt, 
                DataAtualizacao = @DataAtualizacao
            WHERE IdContaCorrente = @IdContaCorrente";

        await _unitOfWork.Connection.ExecuteAsync(sql, conta, _unitOfWork.Transaction);
    }

    public async Task<bool> ExisteAsync(string id)
    {
        const string sql = "SELECT COUNT(1) FROM ContaCorrente WHERE IdContaCorrente = @Id";
        var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(sql, new { Id = id }, _unitOfWork.Transaction);
        return count > 0;
    }

    public async Task<int> GerarProximoNumeroAsync()
    {
        const string sql = "SELECT COALESCE(MAX(Numero), 0) + 1 FROM ContaCorrente";
        return await _unitOfWork.Connection.ExecuteScalarAsync<int>(sql, transaction: _unitOfWork.Transaction);
    }
}
