using BankMore.Shared.Core.Domain;
using BankMore.Shared.Core.Exceptions;
using BankMore.ContaCorrente.Domain.Events;
using BankMore.ContaCorrente.Domain.ValueObjects;
using System.Security.Cryptography;
using System.Text;

namespace BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente;

public class ContaCorrente : AggregateRoot
{
    public string IdContaCorrente { get; private set; } = null!;
    public int Numero { get; private set; }
    public string Cpf { get; private set; } = null!;
    public string Nome { get; private set; } = null!;
    public bool Ativo { get; private set; }
    public decimal Saldo { get; private set; }
    public string SenhaHash { get; private set; } = null!;
    public string Salt { get; private set; } = null!;
    public DateTime DataCriacao { get; private set; }
    public DateTime DataAtualizacao { get; private set; }

    // Lista de movimentos (parte do agregado)
    private readonly List<Movimento> _movimentos = new();
    public IReadOnlyCollection<Movimento> Movimentos => _movimentos.AsReadOnly();

    // Construtor privado para ORM
    private ContaCorrente() { }

    // Factory Method
    public static ContaCorrente Criar(string nome, string cpf, string senha, int numeroGerado)
    {
        // Validações
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException(ErrorCodes.VALIDATION_ERROR, "O nome é obrigatório");

        if (string.IsNullOrWhiteSpace(senha))
            throw new DomainException(ErrorCodes.INVALID_PASSWORD, "A senha é obrigatória");

        if (senha.Length < 6)
            throw new DomainException(ErrorCodes.INVALID_PASSWORD, "A senha deve ter no mínimo 6 caracteres");

        // Validar CPF (será validado no construtor do Cpf)
        var cpfObj = new Cpf(cpf);

        var salt = GerarSalt();
        var senhaHash = HashearSenha(senha, salt);

        var conta = new ContaCorrente
        {
            IdContaCorrente = Guid.NewGuid().ToString(),
            Numero = numeroGerado,
            Cpf = cpfObj.Valor,
            Nome = nome,
            Ativo = true,
            Saldo = 0,
            SenhaHash = senhaHash,
            Salt = salt,
            DataCriacao = DateTime.UtcNow,
            DataAtualizacao = DateTime.UtcNow
        };

        conta.AddDomainEvent(new ContaCriadaEvent(
            conta.IdContaCorrente,
            conta.Numero,
            conta.Nome,
            conta.DataCriacao
        ));

        return conta;
    }

    // Métodos de Negócio (Linguagem Ubíqua)

    public void Ativar()
    {
        if (Ativo)
            throw new DomainException(ErrorCodes.VALIDATION_ERROR, "Conta já está ativa");

        Ativo = true;
        DataAtualizacao = DateTime.UtcNow;

        AddDomainEvent(new ContaAtivadaEvent(IdContaCorrente, Numero, DateTime.UtcNow));
    }

    public void Inativar()
    {
        if (!Ativo)
            throw new DomainException(ErrorCodes.VALIDATION_ERROR, "Conta já está inativa");

        Ativo = false;
        DataAtualizacao = DateTime.UtcNow;

        AddDomainEvent(new ContaInativadaEvent(IdContaCorrente, DateTime.UtcNow));
    }

    public Movimento RealizarMovimento(char tipoMovimento, decimal valor)
    {
        // Validações de negócio
        if (!Ativo)
            throw DomainException.InactiveAccount();

        var movimento = Movimento.Criar(IdContaCorrente, tipoMovimento, valor);
        _movimentos.Add(movimento);

        // Atualiza o saldo
        if (movimento.IsCredito())
            Saldo += valor;
        else if (movimento.IsDebito())
            Saldo -= valor;

        DataAtualizacao = DateTime.UtcNow;

        AddDomainEvent(new MovimentoRealizadoEvent(
            movimento.IdMovimento,
            IdContaCorrente,
            tipoMovimento,
            valor,
            movimento.DataMovimento
        ));

        return movimento;
    }

    public decimal CalcularSaldo()
    {
        var creditos = _movimentos.Where(m => m.IsCredito()).Sum(m => m.Valor);
        var debitos = _movimentos.Where(m => m.IsDebito()).Sum(m => m.Valor);

        return creditos - debitos;
    }

    public bool ValidarSenha(string senha)
    {
        var hash = HashearSenha(senha, Salt);
        return hash == SenhaHash;
    }

    public void AlterarSenha(string senhaAtual, string novaSenha)
    {
        if (!ValidarSenha(senhaAtual))
            throw new DomainException(ErrorCodes.USER_UNAUTHORIZED, "Senha atual incorreta");

        if (novaSenha.Length < 6)
            throw new DomainException(ErrorCodes.INVALID_PASSWORD, "A nova senha deve ter no mínimo 6 caracteres");

        Salt = GerarSalt();
        SenhaHash = HashearSenha(novaSenha, Salt);
        DataAtualizacao = DateTime.UtcNow;
    }

    protected override object GetId() => IdContaCorrente;

    // Métodos estáticos para criptografia

    private static string GerarSalt()
    {
        var saltBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(saltBytes);
        return Convert.ToBase64String(saltBytes);
    }

    private static string HashearSenha(string senha, string salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            senha,
            Convert.FromBase64String(salt),
            600000, // 600.000 iterações (recomendado OWASP 2023)
            HashAlgorithmName.SHA256
        );

        return Convert.ToBase64String(pbkdf2.GetBytes(32));
    }
}
