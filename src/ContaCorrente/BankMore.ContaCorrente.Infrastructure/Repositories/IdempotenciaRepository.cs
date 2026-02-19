using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.ContaCorrente.Infrastructure.Data;
using Dapper;

namespace BankMore.ContaCorrente.Infrastructure.Repositories;

public class IdempotenciaRepository : IIdempotenciaRepository
{
    private readonly UnitOfWork _unitOfWork;

    public IdempotenciaRepository(UnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<string?> ObterResultadoAsync(string chaveIdempotencia)
    {
        const string sql = "SELECT Resultado FROM Idempotencia WHERE ChaveIdempotencia = @ChaveIdempotencia";
        return await _unitOfWork.Connection.QuerySingleOrDefaultAsync<string>(
            sql,
            new { ChaveIdempotencia = chaveIdempotencia },
            _unitOfWork.Transaction);
    }

    public async Task ArmazenarAsync(string chaveIdempotencia, string requisicao, string resultado, string status = "success")
    {
        const string sql = @"
            INSERT INTO Idempotencia 
            (ChaveIdempotencia, Requisicao, Resultado, Status, DataProcessamento)
            VALUES 
            (@ChaveIdempotencia, @Requisicao, @Resultado, @Status, @DataProcessamento)";

        await _unitOfWork.Connection.ExecuteAsync(
            sql,
            new
            {
                ChaveIdempotencia = chaveIdempotencia,
                Requisicao = requisicao,
                Resultado = resultado,
                Status = status,
                DataProcessamento = DateTime.UtcNow
            },
            _unitOfWork.Transaction);
    }

    public async Task<bool> ExisteAsync(string chaveIdempotencia)
    {
        const string sql = "SELECT COUNT(1) FROM Idempotencia WHERE ChaveIdempotencia = @ChaveIdempotencia";
        var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
            sql,
            new { ChaveIdempotencia = chaveIdempotencia },
            _unitOfWork.Transaction);
        return count > 0;
    }
}
