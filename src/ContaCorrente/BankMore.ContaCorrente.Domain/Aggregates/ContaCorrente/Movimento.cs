using BankMore.Shared.Core.Domain;
using BankMore.Shared.Core.Exceptions;

namespace BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente;

public class Movimento : Entity
{
    public string IdMovimento { get; private set; } = null!;
    public string IdContaCorrente { get; private set; } = null!;
    public DateTime DataMovimento { get; private set; }
    public char TipoMovimento { get; private set; }
    public decimal Valor { get; private set; }

    // Construtor privado para  ORM
    private Movimento() { }

    internal static Movimento Criar(string idContaCorrente, char tipoMovimento, decimal valor)
    {
        if (valor <= 0)
            throw DomainException.InvalidValue("O valor deve ser positivo e maior que zero");

        if (tipoMovimento != 'C' && tipoMovimento != 'D')
            throw DomainException.InvalidType("Tipo de movimentação inválido. Use 'C' para Crédito ou 'D' para Débito");

        return new Movimento
        {
            IdMovimento = Guid.NewGuid().ToString(),
            IdContaCorrente = idContaCorrente,
            DataMovimento = DateTime.UtcNow,
            TipoMovimento = tipoMovimento,
            Valor = valor
        };
    }

    protected override object GetId() => IdMovimento;

    public bool IsCredito() => TipoMovimento == 'C';
    public bool IsDebito() => TipoMovimento == 'D';
}
