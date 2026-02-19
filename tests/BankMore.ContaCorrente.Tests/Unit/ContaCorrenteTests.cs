using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using BankMore.Shared.Core.Exceptions;
using FluentAssertions;

namespace BankMore.ContaCorrente.Tests.Unit;

public class ContaCorrenteTests
{
    [Fact]
    public void Criar_ComDadosValidos_DeveCriarConta()
    {
        // Arrange
        var nome = "João Silva";
        var cpf = "11144477735"; // CPF válido
        var senha = "SenhaForte123";
        var numero = 1001;

        // Act
        var conta = ContaCorrenteEntity.Criar(nome, cpf, senha, numero);

        // Assert
        conta.Should().NotBeNull();
        conta.Nome.Should().Be(nome);
        conta.Cpf.Should().Be(cpf);
        conta.Numero.Should().Be(numero);
        conta.Ativo.Should().BeTrue();
    }

    [Fact]
    public void Criar_DeveCriptografarSenha()
    {
        // Arrange
        var senha = "SenhaOriginal123";

        // Act
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", senha, 1001);

        // Assert
        conta.SenhaHash.Should().NotBe(senha);
        conta.SenhaHash.Should().NotBeNullOrEmpty();
        conta.Salt.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ValidarSenha_ComSenhaCorreta_DeveRetornarTrue()
    {
        // Arrange
        var senha = "SenhaCorreta123";
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", senha, 1001);

        // Act
        var resultado = conta.ValidarSenha(senha);

        // Assert
        resultado.Should().BeTrue();
    }

    [Fact]
    public void ValidarSenha_ComSenhaIncorreta_DeveRetornarFalse()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "SenhaCorreta", 1001);

        // Act
        var resultado = conta.ValidarSenha("SenhaErrada");

        // Assert
        resultado.Should().BeFalse();
    }

    [Fact]
    public void RealizarMovimento_Credito_DeveFuncionar()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var movimento = conta.RealizarMovimento('C', 100.50m);

        // Assert
        movimento.Should().NotBeNull();
        movimento.Valor.Should().Be(100.50m);
        movimento.TipoMovimento.Should().Be('C');
    }

    [Fact]
    public void Inativar_ContaAtiva_DeveInativar()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        conta.Inativar();

        // Assert
        conta.Ativo.Should().BeFalse();
    }

    [Fact]
    public void Ativar_ContaInativa_DeveAtivar()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.Inativar();

        // Act
        conta.Ativar();

        // Assert
        conta.Ativo.Should().BeTrue();
    }

    [Fact]
    public void Criar_ComCpfInvalido_DeveLancarExcecao()
    {
        // Arrange & Act
        var act = () => ContaCorrenteEntity.Criar("João Silva", "12345678900", "Senha123", 1001);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_DOCUMENT);
    }

    [Fact]
    public void Criar_ComSenhaCurta_DeveLancarExcecao()
    {
        // Arrange & Act
        var act = () => ContaCorrenteEntity.Criar("João Silva", "11144477735", "123", 1001);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_PASSWORD)
            .WithMessage("*mínimo 6*");
    }

    [Fact]
    public void Criar_ComNomeVazio_DeveLancarExcecao()
    {
        // Arrange & Act
        var act = () => ContaCorrenteEntity.Criar("", "11144477735", "Senha123", 1001);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.VALIDATION_ERROR);
    }

    [Fact]
    public void AlterarSenha_ComSenhaAtualCorreta_DeveAlterarSenha()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "SenhaAntiga", 1001);
        var senhaAtual = "SenhaAntiga";
        var novaSenha = "NovaSenha123";

        // Act
        conta.AlterarSenha(senhaAtual, novaSenha);

        // Assert
        conta.ValidarSenha(novaSenha).Should().BeTrue();
        conta.ValidarSenha(senhaAtual).Should().BeFalse();
    }

    [Fact]
    public void AlterarSenha_ComSenhaAtualIncorreta_DeveLancarExcecao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "SenhaCorreta", 1001);

        // Act
        var act = () => conta.AlterarSenha("SenhaErrada", "NovaSenha123");

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.USER_UNAUTHORIZED);
    }
}
