using BankMore.Shared.Core.Domain;
using BankMore.Shared.Core.Exceptions;

namespace BankMore.ContaCorrente.Domain.ValueObjects;

public class Cpf : ValueObject
{
    public string Valor { get; private set; }

    private Cpf() { Valor = string.Empty; } // Para serialização

    public Cpf(string valor)
    {
        // Remove formatação
        var cpfLimpo = valor.Replace(".", "").Replace("-", "").Trim();

        if (!Validar(cpfLimpo))
            throw DomainException.InvalidDocument();

        Valor = cpfLimpo;
    }

    private bool Validar(string cpf)
    {
        if (cpf.Length != 11)
            return false;

        // Verifica se todos os dígitos são iguais
        if (cpf.All(c => c == cpf[0]))
            return false;

        // Calcula primeiro dígito verificador
        int soma = 0;
        for (int i = 0; i < 9; i++)
            soma += int.Parse(cpf[i].ToString()) * (10 - i);

        int resto = soma % 11;
        int digitoVerificador1 = resto < 2 ? 0 : 11 - resto;

        if (int.Parse(cpf[9].ToString()) != digitoVerificador1)
            return false;

        // Calcula segundo dígito verificador
        soma = 0;
        for (int i = 0; i < 10; i++)
            soma += int.Parse(cpf[i].ToString()) * (11 - i);

        resto = soma % 11;
        int digitoVerificador2 = resto < 2 ? 0 : 11 - resto;

        return int.Parse(cpf[10].ToString()) == digitoVerificador2;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Valor;
    }

    public override string ToString() => Valor;

    public string FormatarCpf()
    {
        return $"{Valor.Substring(0, 3)}.{Valor.Substring(3, 3)}.{Valor.Substring(6, 3)}-{Valor.Substring(9, 2)}";
    }
}
