using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using BankMore.Transferencia.Application.Commands;
using BankMore.Transferencia.Application.DTOs;
using BankMore.Transferencia.Application.Events;
using BankMore.Transferencia.Application.Messaging;
using BankMore.Transferencia.Application.Services;
using BankMore.Transferencia.Domain.Aggregates.Transferencia;
using BankMore.Transferencia.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BankMore.Transferencia.Application.Handlers;

public class CriarTransferenciaHandler : IRequestHandler<CriarTransferenciaCommand, CriarTransferenciaResponse>
{
    private readonly ITransferenciaRepository _transferenciaRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKafkaProducer _kafkaProducer;
    private readonly IContaCorrenteService _contaCorrenteService;
    private readonly ILogger<CriarTransferenciaHandler> _logger;

    public CriarTransferenciaHandler(
        ITransferenciaRepository transferenciaRepository,
        IUnitOfWork unitOfWork,
        IKafkaProducer kafkaProducer,
        IContaCorrenteService contaCorrenteService,
        ILogger<CriarTransferenciaHandler> logger)
    {
        _transferenciaRepository = transferenciaRepository;
        _unitOfWork = unitOfWork;
        _kafkaProducer = kafkaProducer;
        _contaCorrenteService = contaCorrenteService;
        _logger = logger;
    }

    public async Task<CriarTransferenciaResponse> Handle(CriarTransferenciaCommand request, CancellationToken cancellationToken)
    {
        // Verifica idempotência
        if (!string.IsNullOrEmpty(request.IdRequisicao))
        {
            var transferenciaExistente = await _transferenciaRepository.ObterPorIdRequisicaoAsync(request.IdRequisicao);
            if (transferenciaExistente != null)
            {
                _logger.LogInformation(
                    "Requisição duplicada detectada. IdRequisicao: {IdRequisicao}, IdTransferencia: {IdTransferencia}",
                    request.IdRequisicao, transferenciaExistente.IdTransferencia);

                return new CriarTransferenciaResponse
                {
                    IdTransferencia = transferenciaExistente.IdTransferencia,
                    Status = transferenciaExistente.Status.ToString()
                };
            }
        }

        // Valida se a conta origem existe e está ativa
        var validacaoOrigem = await _contaCorrenteService.ValidarContaAsync(
            request.IdContaOrigem, 
            cancellationToken);

        if (!validacaoOrigem.Existe)
        {
            throw new DomainException("INVALID_ACCOUNT", "Conta de origem não encontrada");
        }

        if (!validacaoOrigem.Ativa)
        {
            throw new DomainException("INACTIVE_ACCOUNT", "Conta de origem está inativa");
        }

        // Valida se a conta destino existe e está ativa
        var validacaoDestino = await _contaCorrenteService.ValidarContaAsync(
            request.IdContaDestino, 
            cancellationToken);

        if (!validacaoDestino.Existe)
        {
            throw new DomainException("INVALID_ACCOUNT", "Conta de destino não encontrada");
        }

        if (!validacaoDestino.Ativa)
        {
            throw new DomainException("INACTIVE_ACCOUNT", "Conta de destino está inativa");
        }

        // Cria a saga de transferência
        var transferencia = TransferenciaSaga.Criar(
            request.IdContaOrigem,
            request.IdContaDestino,
            request.Valor,
            request.IdRequisicao
        );

        // Persiste a saga
        await _transferenciaRepository.AdicionarAsync(transferencia);
        await _unitOfWork.CommitAsync(cancellationToken);

        // Publica evento no Kafka para processamento de tarifas
        try
        {
            var eventoKafka = new TransferenciaRealizadaEvent
            {
                IdTransferencia = transferencia.IdTransferencia,
                IdContaOrigem = transferencia.IdContaCorrenteOrigem,
                IdContaDestino = transferencia.IdContaCorrenteDestino,
                ValorTransferencia = transferencia.Valor,
                DataTransferencia = DateTime.UtcNow,
                Status = transferencia.Status.ToString()
            };

            await _kafkaProducer.PublishAsync(
                topic: "transferencias-realizadas",
                key: transferencia.IdTransferencia,
                message: eventoKafka,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Evento de transferência publicado no Kafka - ID: {IdTransferencia}",
                transferencia.IdTransferencia);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro ao publicar evento no Kafka - Transferência: {IdTransferencia}. A transferência foi criada mas a tarifa pode não ser processada.",
                transferencia.IdTransferencia);
            // Não propaga a exceção pois a transferência já foi criada
        }

        return new CriarTransferenciaResponse
        {
            IdTransferencia = transferencia.IdTransferencia,
            Status = transferencia.Status.ToString()
        };
    }
}
