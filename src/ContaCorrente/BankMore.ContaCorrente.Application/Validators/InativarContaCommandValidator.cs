using BankMore.ContaCorrente.Application.Commands;
using BankMore.Shared.Core.Exceptions;
using FluentValidation;

namespace BankMore.ContaCorrente.Application.Validators;

public class InativarContaCommandValidator : AbstractValidator<InativarContaCommand>
{
    public InativarContaCommandValidator()
    {
        RuleFor(x => x.NumeroConta)
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.INVALID_ACCOUNT)
            .WithMessage("Número da conta inválido");

        RuleFor(x => x.Senha)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_PASSWORD)
            .WithMessage("Senha é obrigatória");
    }
}
