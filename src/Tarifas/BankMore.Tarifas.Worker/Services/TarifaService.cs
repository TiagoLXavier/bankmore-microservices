using BankMore.Shared.Core.Data;
using BankMore.Tarifas.Domain.Aggregates.Tarifa;
using BankMore.Tarifas.Domain.Enums;
using BankMore.Tarifas.Domain.Repositories;
using BankMore.Tarifas.Worker.Events;
using BankMore.Tarifas.Worker.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BankMore.Tarifas.Worker.Services;

public class TarifaService : ITarifaService
{
    private readonly ITarifaRepository _tarifaRepository;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TarifaService> _logger;
    private readonly IKafkaProducer _kafkaProducer;

    public TarifaService(
        ITarifaRepository tarifaRepository,
        IIdempotenciaRepository idempotenciaRepository,
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        ILogger<TarifaService> logger,
        IKafkaProducer kafkaProducer)
    {
        _tarifaRepository = tarifaRepository;
        _idempotenciaRepository = idempotenciaRepository;
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _logger = logger;
        _kafkaProducer = kafkaProducer;
    }

    public async Task ProcessarTarifaTransferenciaAsync(
        string idTransferencia,
        string idContaOrigem,
        decimal valorTransferencia,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Chave de idempotência baseada no ID da transferência
            var chaveIdempotencia = $"tarifa-transferencia-{idTransferencia}";

            // Configura o repository para usar o UnitOfWork
            _tarifaRepository.SetUnitOfWork(_unitOfWork);

            // Verifica idempotência - se já foi processado, retorna imediatamente
            var jaProcessado = await _idempotenciaRepository.ExisteAsync(chaveIdempotencia);
            if (jaProcessado)
            {
                _logger.LogWarning(
                    "Tarifa já processada para a transferência {IdTransferencia}. Ignorando processamento duplicado.",
                    idTransferencia);
                return;
            }

            // Obtém o valor da tarifa do appsettings.json
            var valorTarifa = _configuration.GetValue<decimal>("Tarifas:ValorTransferencia", 2.00m);

            _logger.LogInformation(
                "Processando tarifa - Transferência: {IdTransferencia}, Conta: {IdConta}, Valor Tarifa: {ValorTarifa}",
                idTransferencia,
                idContaOrigem,
                valorTarifa);

            // Cria a tarifa usando o método factory
            var tarifa = Tarifa.CriarTarifaTransferencia(
                idContaCorrente: idContaOrigem,
                idTransferencia: idTransferencia,
                valorTarifa: valorTarifa
            );

            // Persiste a tarifa com retry para tratar database lock
            var saved = false;
            var retryCount = 0;
            var maxRetries = 10;

            while (!saved && retryCount < maxRetries)
            {
                try
                {
                    await _tarifaRepository.AdicionarAsync(tarifa);
                    await _unitOfWork.CommitAsync(cancellationToken);
                    saved = true;
                }
                catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteErrorCode == 19) // CONSTRAINT violation (duplicate)
                {
                    _logger.LogWarning(
                        "Tarifa duplicada detectada durante inserção (race condition) - Transferência: {IdTransferencia}. Ignorando.",
                        idTransferencia);
                    
                    // Registra idempotência mesmo em caso de duplicata detectada pelo constraint
                    await _idempotenciaRepository.ArmazenarAsync(
                        chaveIdempotencia,
                        $"IdTransferencia={idTransferencia},Conta={idContaOrigem}",
                        tarifa.IdTarifa,
                        "duplicate");
                    await _unitOfWork.CommitAsync(cancellationToken);
                    
                    return; // Tarifa já foi criada por outro processo
                }
                catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteErrorCode == 5) // Database locked
                {
                    retryCount++;
                    if (retryCount >= maxRetries)
                    {
                        _logger.LogError("Falha ao salvar tarifa após {Retries} tentativas devido a database lock", maxRetries);
                        throw;
                    }

                    _logger.LogWarning("Database locked, tentativa {Retry} de {MaxRetries}. Aguardando...", retryCount, maxRetries);
                    await Task.Delay(TimeSpan.FromMilliseconds(500 + (200 * retryCount)), cancellationToken);
                }
            }

            // Registra idempotência após sucesso
            await _idempotenciaRepository.ArmazenarAsync(
                chaveIdempotencia,
                $"IdTransferencia={idTransferencia},Conta={idContaOrigem},Valor={valorTarifa}",
                tarifa.IdTarifa,
                "success");
            await _unitOfWork.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Tarifa criada com sucesso - ID: {IdTarifa}, Transferência: {IdTransferencia}, Valor: {Valor}",
                tarifa.IdTarifa,
                idTransferencia,
                valorTarifa);

            // Publica evento no Kafka para débito da tarifa na conta corrente
            await PublicarEventoTarifacaoRealizadaAsync(tarifa, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro ao processar tarifa - Transferência: {IdTransferencia}, Conta: {IdConta}",
                idTransferencia,
                idContaOrigem);
            throw;
        }
    }

    private async Task PublicarEventoTarifacaoRealizadaAsync(Tarifa tarifa, CancellationToken cancellationToken)
    {
        try
        {
            var topic = _configuration["Kafka:TopicTarifacoesRealizadas"] ?? "tarifacoes-realizadas";

            var evento = new TarifacaoRealizadaEvent
            {
                IdTarifa = tarifa.IdTarifa,
                IdContaCorrente = tarifa.IdContaCorrente,
                ValorTarifado = tarifa.Valor,
                DataHoraTarifacao = tarifa.DataHoraCriacao,
                TipoTarifa = tarifa.Tipo.ToString(),
                IdTransferencia = tarifa.IdTransferencia
            };

            await _kafkaProducer.PublishAsync(
                topic,
                tarifa.IdContaCorrente,
                evento,
                cancellationToken);

            _logger.LogInformation(
                "Evento de tarifação realizada publicado no Kafka - ID Tarifa: {IdTarifa}, Conta: {IdConta}, Valor: {Valor}",
                tarifa.IdTarifa,
                tarifa.IdContaCorrente,
                tarifa.Valor);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro ao publicar evento de tarifação realizada - ID Tarifa: {IdTarifa}",
                tarifa.IdTarifa);
            // Não lança exceção para não interromper o fluxo principal
        }
    }
}
