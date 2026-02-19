using BankMore.ContaCorrente.Application.DTOs;
using BankMore.ContaCorrente.Application.Queries;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Exceptions;
using MediatR;

namespace BankMore.ContaCorrente.Application.Handlers;

public class ConsultarSaldoHandler : IRequestHandler<ConsultarSaldoQuery, ConsultarSaldoResponse>
{
    private readonly IContaCorrenteRepository _contaRepository;

    public ConsultarSaldoHandler(IContaCorrenteRepository contaRepository)
    {
        _contaRepository = contaRepository;
    }

    public async Task<ConsultarSaldoResponse> Handle(ConsultarSaldoQuery request, CancellationToken cancellationToken)
    {
        var conta = await _contaRepository.ObterPorNumeroAsync(request.NumeroConta);
        if (conta == null)
        {
            throw DomainException.InvalidAccount();
        }

        if (!conta.Ativo)
        {
            throw DomainException.InactiveAccount();
        }

        return new ConsultarSaldoResponse
        {
            NumeroConta = conta.Numero,
            NomeTitular = conta.Nome,
            DataHoraConsulta = DateTime.UtcNow,
            Saldo = conta.Saldo
        };
    }
}
