using BankMore.ContaCorrente.Application.Commands;
using BankMore.Shared.Core.Exceptions;
using FluentValidation;

namespace BankMore.ContaCorrente.Application.Validators;

public class CadastrarContaCommandValidator : AbstractValidator<CadastrarContaCommand>
{
    public CadastrarContaCommandValidator()
    {
        RuleFor(x => x.Cpf)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_DOCUMENT)
            .WithMessage("CPF é obrigatório")
            .Must(BeValidCpf)
            .WithErrorCode(ErrorCodes.INVALID_DOCUMENT)
            .WithMessage("CPF inválido");

        RuleFor(x => x.Nome)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_VALUE)
            .WithMessage("Nome é obrigatório");

        RuleFor(x => x.Senha)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.INVALID_PASSWORD)
            .WithMessage("Senha é obrigatória")
            .MinimumLength(6)
            .WithErrorCode(ErrorCodes.INVALID_PASSWORD)
            .WithMessage("Senha deve ter no mínimo 6 caracteres");
    }

    private bool BeValidCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return false;

        cpf = cpf.Replace(".", "").Replace("-", "").Trim();

        if (cpf.Length != 11)
            return false;

        if (!cpf.All(char.IsDigit))
            return false;

        // Verifica se todos os dígitos são iguais
        if (cpf.Distinct().Count() == 1)
            return false;

        // Calcula primeiro dígito verificador
        int soma = 0;
        for (int i = 0; i < 9; i++)
            soma += (cpf[i] - '0') * (10 - i);

        int resto = soma % 11;
        int digito1 = resto < 2 ? 0 : 11 - resto;

        if (digito1 != (cpf[9] - '0'))
            return false;

        // Calcula segundo dígito verificador
        soma = 0;
        for (int i = 0; i < 10; i++)
            soma += (cpf[i] - '0') * (11 - i);

        resto = soma % 11;
        int digito2 = resto < 2 ? 0 : 11 - resto;

        return digito2 == (cpf[10] - '0');
    }
}
