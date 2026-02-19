using BankMore.Transferencia.Application.Commands;
using BankMore.Shared.Core.Exceptions;
using FluentValidation;

namespace BankMore.Transferencia.Application.Validators;

public class CriarTransferenciaCommandValidator : AbstractValidator<CriarTransferenciaCommand>
{
    public CriarTransferenciaCommandValidator()
    {
        RuleFor(x => x.IdContaOrigem)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_ACCOUNT)
            .WithMessage("Conta de origem é obrigatória");

        RuleFor(x => x.IdContaDestino)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_ACCOUNT)
            .WithMessage("Conta de destino é obrigatória");

        RuleFor(x => x.Valor)
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.INVALID_VALUE)
            .WithMessage("Valor deve ser maior que zero");

        RuleFor(x => x)
            .Must(x => x.IdContaOrigem != x.IdContaDestino)
            .WithErrorCode(ErrorCodes.SAME_ACCOUNT_TRANSFER)
            .WithMessage("Não é permitido transferir para a mesma conta");
    }
}
