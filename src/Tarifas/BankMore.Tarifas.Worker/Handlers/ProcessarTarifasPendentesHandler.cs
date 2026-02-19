using BankMore.Shared.Core.Data;
using BankMore.Tarifas.Domain.Repositories;
using BankMore.Tarifas.Infrastructure.Data;
using BankMore.Tarifas.Worker.Commands;
using Dapper;
using MediatR;

namespace BankMore.Tarifas.Worker.Handlers;

public class ProcessarTarifasPendentesHandler : IRequestHandler<ProcessarTarifasPendentesCommand, int>
{
    private readonly ITarifaRepository _tarifaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly ILogger<ProcessarTarifasPendentesHandler> _logger;

    public ProcessarTarifasPendentesHandler(
        ITarifaRepository tarifaRepository,
        IUnitOfWork unitOfWork,
        SqliteConnectionFactory connectionFactory,
        ILogger<ProcessarTarifasPendentesHandler> logger)
    {
        _tarifaRepository = tarifaRepository;
        _unitOfWork = unitOfWork;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<int> Handle(ProcessarTarifasPendentesCommand request, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Iniciando processamento de tarifas pendentes...");

            // Busca tarifas não cobradas
            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);

            const string sql = "SELECT * FROM Tarifas WHERE Cobrada = 0 ORDER BY DataHoraCriacao";
            var tarifasDb = await connection.QueryAsync(sql);

            var tarifasPendentes = tarifasDb.ToList();

            if (tarifasPendentes.Count == 0)
            {
                _logger.LogInformation("Nenhuma tarifa pendente encontrada");
                return 0;
            }

            _logger.LogInformation("Encontradas {Count} tarifas pendentes", tarifasPendentes.Count);

            // Configura UnitOfWork no repositório
            _tarifaRepository.SetUnitOfWork(_unitOfWork);

            int processadas = 0;

            foreach (var tarifaDb in tarifasPendentes)
            {
                try
                {
                    var idTarifa = (string)tarifaDb.IdTarifa;
                    var tarifa = await _tarifaRepository.ObterPorIdAsync(idTarifa);

                    if (tarifa == null)
                    {
                        _logger.LogWarning("Tarifa {IdTarifa} não encontrada", idTarifa);
                        continue;
                    }

                    // Na vida real, aqui faria uma chamada HTTP para a API de ContaCorrente
                    // para debitar o valor da tarifa. Por simplicidade, apenas marcamos como cobrada.

                    tarifa.MarcarComoCobrada();
                    await _tarifaRepository.AtualizarAsync(tarifa);

                    await _unitOfWork.CommitAsync(cancellationToken);

                    processadas++;

                    _logger.LogInformation(
                        "Tarifa {IdTarifa} processada. Conta: {IdConta}, Valor: {Valor}",
                        tarifa.IdTarifa,
                        tarifa.IdContaCorrente,
                        tarifa.Valor);
                }
                catch (Exception ex)
                {
                    var id = (string)tarifaDb.IdTarifa;
                    _logger.LogError(ex, "Erro ao processar tarifa {IdTarifa}", id);
                }
            }

            _logger.LogInformation("Processamento concluído. Total processadas: {Total}", processadas);

            return processadas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar tarifas pendentes");
            throw;
        }
    }
}
