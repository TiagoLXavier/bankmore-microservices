using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using MediatR;

namespace BankMore.ContaCorrente.Application.Handlers;

public class InativarContaHandler : IRequestHandler<InativarContaCommand, Unit>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InativarContaHandler(
        IContaCorrenteRepository contaRepository,
        IUnitOfWork unitOfWork)
    {
        _contaRepository = contaRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Unit> Handle(InativarContaCommand request, CancellationToken cancellationToken)
    {
        var conta = await _contaRepository.ObterPorNumeroAsync(request.NumeroConta);
        if (conta == null)
        {
            throw DomainException.InvalidAccount();
        }

        if (!conta.ValidarSenha(request.Senha))
        {
            throw new DomainException(ErrorCodes.USER_UNAUTHORIZED, "Senha inválida");
        }

        conta.Inativar();

        await _contaRepository.AtualizarAsync(conta);
        await _unitOfWork.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
