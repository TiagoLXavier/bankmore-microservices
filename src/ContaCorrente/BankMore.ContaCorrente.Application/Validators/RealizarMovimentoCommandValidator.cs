using BankMore.ContaCorrente.Application.Commands;
using BankMore.Shared.Core.Exceptions;
using FluentValidation;

namespace BankMore.ContaCorrente.Application.Validators;

public class RealizarMovimentoCommandValidator : AbstractValidator<RealizarMovimentoCommand>
{
    public RealizarMovimentoCommandValidator()
    {
        RuleFor(x => x.IdRequisicao)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_VALUE)
            .WithMessage("ID da requisição é obrigatório");

        RuleFor(x => x.NumeroConta)
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.INVALID_ACCOUNT)
            .WithMessage("Número da conta inválido");

        RuleFor(x => x.TipoMovimento)
            .Must(t => t == 'C' || t == 'D')
            .WithErrorCode(ErrorCodes.INVALID_TYPE)
            .WithMessage("Tipo de movimento deve ser 'C' (crédito) ou 'D' (débito)");

        RuleFor(x => x.Valor)
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.INVALID_VALUE)
            .WithMessage("Valor deve ser maior que zero");
    }
}
