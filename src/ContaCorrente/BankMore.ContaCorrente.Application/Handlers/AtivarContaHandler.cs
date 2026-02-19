using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using MediatR;

namespace BankMore.ContaCorrente.Application.Handlers;

public class AtivarContaHandler : IRequestHandler<AtivarContaCommand, Unit>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AtivarContaHandler(
        IContaCorrenteRepository contaRepository,
        IUnitOfWork unitOfWork)
    {
        _contaRepository = contaRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(AtivarContaCommand request, CancellationToken cancellationToken)
    {
        var conta = await _contaRepository.ObterPorNumeroAsync(request.NumeroConta);
        if (conta == null)
        {
            throw DomainException.InvalidAccount();
        }

        conta.Ativar();

        await _contaRepository.AtualizarAsync(conta);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
