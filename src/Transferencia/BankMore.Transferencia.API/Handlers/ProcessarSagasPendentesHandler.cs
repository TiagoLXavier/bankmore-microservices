using BankMore.Shared.Core.Data;
using BankMore.Transferencia.API.Commands;
using BankMore.Transferencia.API.Services;
using BankMore.Transferencia.Application.Messaging;
using BankMore.Transferencia.Application.Services;
using BankMore.Transferencia.Domain.Enums;
using BankMore.Transferencia.Domain.Repositories;
using BankMore.Transferencia.Infrastructure.Data;
using Dapper;
using MediatR;

namespace BankMore.Transferencia.API.Handlers;

public class ProcessarSagasPendentesHandler : IRequestHandler<ProcessarSagasPendentesCommand, int>
{
    private readonly ITransferenciaRepository _transferenciaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IContaCorrenteService _contaCorrenteService;
    private readonly IKafkaProducer _kafkaProducer;
    private readonly ILogger<ProcessarSagasPendentesHandler> _logger;
    private readonly IConfiguration _configuration;

    public ProcessarSagasPendentesHandler(
        ITransferenciaRepository transferenciaRepository,
        IUnitOfWork unitOfWork,
        SqliteConnectionFactory connectionFactory,
        IContaCorrenteService contaCorrenteService,
        IKafkaProducer kafkaProducer,
        ILogger<ProcessarSagasPendentesHandler> logger,
        IConfiguration configuration)
    {
        _transferenciaRepository = transferenciaRepository;
        _unitOfWork = unitOfWork;
        _connectionFactory = connectionFactory;
        _contaCorrenteService = contaCorrenteService;
        _kafkaProducer = kafkaProducer;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<int> Handle(ProcessarSagasPendentesCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Busca transferências pendentes
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            const string sql = @"
                SELECT IdTransferencia, IdContaCorrenteOrigem, IdContaCorrenteDestino, Valor, Status 
                FROM TransferenciaSaga 
                WHERE Status = 0 
                ORDER BY DataHoraCriacao 
                LIMIT 10";

            var transferenciasPendentes = await connection.QueryAsync(sql);
            var lista = transferenciasPendentes.ToList();

            if (lista.Count == 0)
            {
                return 0;
            }

            _logger.LogInformation("Encontradas {Count} transferências pendentes para processar", lista.Count);

            int processadas = 0;

            foreach (var transferenciaDb in lista)
            {
                var idTransferencia = (string)transferenciaDb.IdTransferencia;

                try
                {
                    var transferencia = await _transferenciaRepository.ObterPorIdAsync(idTransferencia);

                    if (transferencia == null || transferencia.Status != StatusSaga.Pending)
                    {
                        continue;
                    }

                    _logger.LogInformation(
                        "Processando transferência {IdTransferencia}. Origem: {Origem}, Destino: {Destino}, Valor: {Valor}",
                        idTransferencia,
                        transferencia.IdContaCorrenteOrigem,
                        transferencia.IdContaCorrenteDestino,
                        transferencia.Valor);

                    // Etapa 1: Debitar conta origem
                    var debitoOk = await _contaCorrenteService.DebitarAsync(
                        transferencia.IdContaCorrenteOrigem,
                        transferencia.Valor,
                        $"Transferência {idTransferencia}",
                        cancellationToken);

                    if (!debitoOk)
                    {
                        _logger.LogWarning("Falha ao debitar conta origem. Transferência {IdTransferencia} marcada como falhada", idTransferencia);
                        transferencia.MarcarFalha("Falha ao debitar conta origem");
                        await _transferenciaRepository.AtualizarAsync(transferencia);
                        await _unitOfWork.CommitAsync(cancellationToken);
                        continue;
                    }

                    // Marca origem debitada
                    transferencia.MarcarOrigemDebitada();
                    await _transferenciaRepository.AtualizarAsync(transferencia);
                    await _unitOfWork.CommitAsync(cancellationToken);

                    // Etapa 2: Creditar conta destino
                    var creditoOk = await _contaCorrenteService.CreditarAsync(
                        transferencia.IdContaCorrenteDestino,
                        transferencia.Valor,
                        $"Transferência {idTransferencia}",
                        cancellationToken);

                    if (!creditoOk)
                    {
                        _logger.LogWarning("Falha ao creditar conta destino. Iniciando compensação para {IdTransferencia}", idTransferencia);

                        // Inicia compensação (estornar débito)
                        transferencia.IniciarCompensacao("Falha ao creditar conta destino");
                        await _transferenciaRepository.AtualizarAsync(transferencia);
                        await _unitOfWork.CommitAsync(cancellationToken);

                        // Tenta estornar o débito
                        var estornoOk = await _contaCorrenteService.CreditarAsync(
                            transferencia.IdContaCorrenteOrigem,
                            transferencia.Valor,
                            $"Estorno transferência {idTransferencia}",
                            cancellationToken);

                        if (estornoOk)
                        {
                            transferencia.MarcarCompensado();
                            _logger.LogInformation("Compensação concluída para transferência {IdTransferencia}", idTransferencia);
                        }
                        else
                        {
                            transferencia.MarcarFalha("Falha ao creditar destino e estornar origem");
                            _logger.LogError("CRÍTICO: Falha ao compensar transferência {IdTransferencia}. Requer intervenção manual!", idTransferencia);
                        }

                        await _transferenciaRepository.AtualizarAsync(transferencia);
                        await _unitOfWork.CommitAsync(cancellationToken);
                        continue;
                    }

                    // Etapa 3: Marca destino creditado (transferência completa)
                    transferencia.MarcarDestinoСreditado();
                    await _transferenciaRepository.AtualizarAsync(transferencia);
                    await _unitOfWork.CommitAsync(cancellationToken);

                    // Etapa 4: Publica evento no Kafka para geração de tarifa
                    await PublicarEventoTransferenciaRealizadaAsync(transferencia, cancellationToken);

                    processadas++;

                    _logger.LogInformation(
                        "✅ Transferência {IdTransferencia} concluída com sucesso!",
                        idTransferencia);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar transferência {IdTransferencia}", idTransferencia);
                }
            }

            return processadas;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar sagas pendentes");
            throw;
        }
    }

    private async Task PublicarEventoTransferenciaRealizadaAsync(
        Domain.Aggregates.Transferencia.TransferenciaSaga transferencia,
        CancellationToken cancellationToken)
    {
        try
        {
            var topic = _configuration["Kafka:TopicTransferenciasRealizadas"] ?? "transferencias-realizadas";

            var evento = new Application.Events.TransferenciaRealizadaEvent
            {
                IdTransferencia = transferencia.IdTransferencia,
                IdContaOrigem = transferencia.IdContaCorrenteOrigem,
                IdContaDestino = transferencia.IdContaCorrenteDestino,
                ValorTransferencia = transferencia.Valor,
                DataTransferencia = DateTime.UtcNow,
                Status = "Concluída"
            };

            await _kafkaProducer.PublishAsync(
                topic,
                transferencia.IdTransferencia,
                evento,
                cancellationToken);

            _logger.LogInformation(
                "Evento de transferência realizada publicado no Kafka. IdTransferencia: {IdTransferencia}",
                transferencia.IdTransferencia);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro ao publicar evento de transferência realizada. IdTransferencia: {IdTransferencia}",
                transferencia.IdTransferencia);
            // Não lança exceção para não interromper o fluxo principal
        }
    }
}
