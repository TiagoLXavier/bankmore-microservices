using BankMore.Shared.Core.Exceptions;
using BankMore.Transferencia.Application.DTOs;
using BankMore.Transferencia.Application.Queries;
using BankMore.Transferencia.Domain.Repositories;
using MediatR;

namespace BankMore.Transferencia.Application.Handlers;

public class ConsultarTransferenciaHandler : IRequestHandler<ConsultarTransferenciaQuery, ConsultarTransferenciaResponse>
{
    private readonly ITransferenciaRepository _transferenciaRepository;

    public ConsultarTransferenciaHandler(ITransferenciaRepository transferenciaRepository)
    {
        _transferenciaRepository = transferenciaRepository;
    }

    public async Task<ConsultarTransferenciaResponse> Handle(ConsultarTransferenciaQuery request, CancellationToken cancellationToken)
    {
        var transferencia = await _transferenciaRepository.ObterPorIdAsync(request.IdTransferencia);

        if (transferencia == null)
        {
            throw new DomainException(ErrorCodes.TRANSFER_FAILED, "Transferência não encontrada");
        }

        return new ConsultarTransferenciaResponse
        {
            IdTransferencia = transferencia.IdTransferencia,
            IdContaOrigem = transferencia.IdContaCorrenteOrigem,
            IdContaDestino = transferencia.IdContaCorrenteDestino,
            Valor = transferencia.Valor,
            Status = transferencia.Status.ToString(),
            DataHoraCriacao = transferencia.DataHoraCriacao,
            Erro = transferencia.Erro
        };
    }
}
