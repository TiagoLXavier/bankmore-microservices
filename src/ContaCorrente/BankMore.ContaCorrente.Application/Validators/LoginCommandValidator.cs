using BankMore.ContaCorrente.Application.Commands;
using BankMore.Shared.Core.Exceptions;
using FluentValidation;

namespace BankMore.ContaCorrente.Application.Validators;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.NumeroContaOuCpf)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_VALUE)
            .WithMessage("Número da conta ou CPF é obrigatório");

        RuleFor(x => x.Senha)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_PASSWORD)
            .WithMessage("Senha é obrigatória");
    }
}
