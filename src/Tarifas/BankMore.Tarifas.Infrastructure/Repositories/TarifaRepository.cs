using BankMore.Tarifas.Domain.Aggregates.Tarifa;
using BankMore.Tarifas.Domain.Enums;
using BankMore.Tarifas.Domain.Repositories;
using BankMore.Tarifas.Infrastructure.Data;
using BankMore.Shared.Core.Data;
using Dapper;

namespace BankMore.Tarifas.Infrastructure.Repositories;

public class TarifaRepository : ITarifaRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private UnitOfWork? _unitOfWork;

    public TarifaRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public void SetUnitOfWork(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork as UnitOfWork;
    }

    public async Task AdicionarAsync(Tarifa tarifa)
    {
        const string sql = @"
            INSERT INTO Tarifas (IdTarifa, IdContaCorrente, IdTransferencia, Tipo, Valor, DataHoraCriacao, Cobrada, DataHoraCobranca)
            VALUES (@IdTarifa, @IdContaCorrente, @IdTransferencia, @Tipo, @Valor, @DataHoraCriacao, @Cobrada, @DataHoraCobranca)";

        if (_unitOfWork != null)
        {
            // Usa a conexão e transação do UnitOfWork
            await _unitOfWork.Connection.ExecuteAsync(sql, new
            {
                tarifa.IdTarifa,
                tarifa.IdContaCorrente,
                tarifa.IdTransferencia,
                Tipo = (int)tarifa.Tipo,
                tarifa.Valor,
                tarifa.DataHoraCriacao,
                tarifa.Cobrada,
                tarifa.DataHoraCobranca
            }, _unitOfWork.Transaction);
        }
        else
        {
            // Fallback: usa conexão própria (para operações sem UnitOfWork)
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new
            {
                tarifa.IdTarifa,
                tarifa.IdContaCorrente,
                tarifa.IdTransferencia,
                Tipo = (int)tarifa.Tipo,
                tarifa.Valor,
                tarifa.DataHoraCriacao,
                tarifa.Cobrada,
                tarifa.DataHoraCobranca
            });
        }
    }

    public async Task<Tarifa?> ObterPorIdAsync(string id)
    {
        const string sql = "SELECT * FROM Tarifas WHERE IdTarifa = @Id";

        if (_unitOfWork != null)
        {
            var result = await _unitOfWork.Connection.QuerySingleOrDefaultAsync<TarifaDb>(sql, new { Id = id }, _unitOfWork.Transaction);
            return result?.ToDomain();
        }
        else
        {
            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QuerySingleOrDefaultAsync<TarifaDb>(sql, new { Id = id });
            return result?.ToDomain();
        }
    }

    public async Task<List<Tarifa>> ObterPorContaAsync(string idContaCorrente)
    {
        const string sql = "SELECT * FROM Tarifas WHERE IdContaCorrente = @IdContaCorrente ORDER BY DataHoraCriacao DESC";

        if (_unitOfWork != null)
        {
            var results = await _unitOfWork.Connection.QueryAsync<TarifaDb>(sql, new { IdContaCorrente = idContaCorrente }, _unitOfWork.Transaction);
            return results.Select(r => r.ToDomain()).ToList();
        }
        else
        {
            using var connection = _connectionFactory.CreateConnection();
            var results = await connection.QueryAsync<TarifaDb>(sql, new { IdContaCorrente = idContaCorrente });
            return results.Select(r => r.ToDomain()).ToList();
        }
    }

    public async Task<Tarifa?> ObterPorTransferenciaAsync(string idTransferencia)
    {
        const string sql = "SELECT * FROM Tarifas WHERE IdTransferencia = @IdTransferencia";

        if (_unitOfWork != null)
        {
            var result = await _unitOfWork.Connection.QuerySingleOrDefaultAsync<TarifaDb>(sql, new { IdTransferencia = idTransferencia }, _unitOfWork.Transaction);
            return result?.ToDomain();
        }
        else
        {
            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QuerySingleOrDefaultAsync<TarifaDb>(sql, new { IdTransferencia = idTransferencia });
            return result?.ToDomain();
        }
    }

    public async Task AtualizarAsync(Tarifa tarifa)
    {
        const string sql = @"
            UPDATE Tarifas 
            SET Cobrada = @Cobrada, DataHoraCobranca = @DataHoraCobranca
            WHERE IdTarifa = @IdTarifa";

        if (_unitOfWork != null)
        {
            await _unitOfWork.Connection.ExecuteAsync(sql, new
            {
                tarifa.Cobrada,
                tarifa.DataHoraCobranca,
                tarifa.IdTarifa
            }, _unitOfWork.Transaction);
        }
        else
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync(sql, new
            {
                tarifa.Cobrada,
                tarifa.DataHoraCobranca,
                tarifa.IdTarifa
            });
        }
    }

    // DTO para mapeamento do banco
    private class TarifaDb
    {
        public string IdTarifa { get; set; } = null!;
        public string IdContaCorrente { get; set; } = null!;
        public string? IdTransferencia { get; set; }
        public int Tipo { get; set; }
        public decimal Valor { get; set; }
        public DateTime DataHoraCriacao { get; set; }
        public bool Cobrada { get; set; }
        public DateTime? DataHoraCobranca { get; set; }

        public Tarifa ToDomain()
        {
            // Usa reflection para criar instância privada
            var tarifa = (Tarifa)Activator.CreateInstance(typeof(Tarifa), true)!;

            // Define propriedades usando reflection
            typeof(Tarifa).GetProperty(nameof(IdTarifa))!.SetValue(tarifa, IdTarifa);
            typeof(Tarifa).GetProperty(nameof(IdContaCorrente))!.SetValue(tarifa, IdContaCorrente);
            typeof(Tarifa).GetProperty(nameof(IdTransferencia))!.SetValue(tarifa, IdTransferencia);
            typeof(Tarifa).GetProperty(nameof(Tipo))!.SetValue(tarifa, (TipoTarifa)Tipo);
            typeof(Tarifa).GetProperty(nameof(Valor))!.SetValue(tarifa, Valor);
            typeof(Tarifa).GetProperty(nameof(DataHoraCriacao))!.SetValue(tarifa, DataHoraCriacao);
            typeof(Tarifa).GetProperty(nameof(Cobrada))!.SetValue(tarifa, Cobrada);
            typeof(Tarifa).GetProperty(nameof(DataHoraCobranca))!.SetValue(tarifa, DataHoraCobranca);

            return tarifa;
        }
    }
}
