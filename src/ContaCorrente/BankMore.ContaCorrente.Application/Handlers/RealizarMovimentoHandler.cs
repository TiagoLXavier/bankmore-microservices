using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using MediatR;

namespace BankMore.ContaCorrente.Application.Handlers;

public class RealizarMovimentoHandler : IRequestHandler<RealizarMovimentoCommand, Unit>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RealizarMovimentoHandler(
        IContaCorrenteRepository contaRepository,
        IUnitOfWork unitOfWork)
    {
        _contaRepository = contaRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(RealizarMovimentoCommand request, CancellationToken cancellationToken)
    {
        // Idempotência já verificada pelo IdempotencyBehavior (Redis + Banco)
        // Aqui apenas processamos a lógica de negócio

        var conta = await _contaRepository.ObterPorNumeroAsync(request.NumeroConta);
        if (conta == null)
        {
            throw DomainException.InvalidAccount();
        }

        if (!conta.Ativo)
        {
            throw DomainException.InactiveAccount();
        }

        // Realiza movimento
        conta.RealizarMovimento(request.TipoMovimento, request.Valor);

        // Atualiza conta no banco
        await _contaRepository.AtualizarAsync(conta);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
