using BankMore.Transferencia.Application.DTOs;
using BankMore.Transferencia.Application.Queries;
using BankMore.Transferencia.Domain.Repositories;
using MediatR;

namespace BankMore.Transferencia.Application.Handlers;

public class ListarTransferenciasPorContaHandler : IRequestHandler<ListarTransferenciasPorContaQuery, List<ConsultarTransferenciaResponse>>
{
    private readonly ITransferenciaRepository _transferenciaRepository;

    public ListarTransferenciasPorContaHandler(ITransferenciaRepository transferenciaRepository)
    {
        _transferenciaRepository = transferenciaRepository;
    }

    public async Task<List<ConsultarTransferenciaResponse>> Handle(ListarTransferenciasPorContaQuery request, CancellationToken cancellationToken)
    {
        var transferencias = await _transferenciaRepository.ObterPorContaAsync(request.IdContaCorrente);

        return transferencias.Select(t => new ConsultarTransferenciaResponse
        {
            IdTransferencia = t.IdTransferencia,
            IdContaOrigem = t.IdContaCorrenteOrigem,
            IdContaDestino = t.IdContaCorrenteDestino,
            Valor = t.Valor,
            Status = t.Status.ToString(),
            DataHoraCriacao = t.DataHoraCriacao,
            Erro = t.Erro
        }).ToList();
    }
}
