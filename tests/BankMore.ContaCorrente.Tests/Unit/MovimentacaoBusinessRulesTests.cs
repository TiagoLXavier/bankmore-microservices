using BankMore.Shared.Core.Exceptions;
using FluentAssertions;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;

namespace BankMore.ContaCorrente.Tests.Unit;

/// <summary>
/// Testes de unidade para validar regras de negócio de movimentação
/// Especialmente a regra: "Apenas crédito pode ser aceito em conta de terceiros"
/// </summary>
public class MovimentacaoBusinessRulesTests
{
    [Fact]
    public void RealizarMovimento_CreditoComValorPositivo_DeveAdicionar()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var movimento = conta.RealizarMovimento('C', 250.00m);

        // Assert
        movimento.Should().NotBeNull();
        movimento.TipoMovimento.Should().Be('C');
        movimento.Valor.Should().Be(250.00m);
        conta.Saldo.Should().Be(250.00m);
    }

    [Fact]
    public void RealizarMovimento_DebitoComValorPositivo_DeveSubtrair()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 500.00m);

        // Act
        var movimento = conta.RealizarMovimento('D', 150.00m);

        // Assert
        movimento.Should().NotBeNull();
        movimento.TipoMovimento.Should().Be('D');
        movimento.Valor.Should().Be(150.00m);
        conta.Saldo.Should().Be(350.00m);
    }

    [Fact]
    public void RealizarMovimento_ValorZero_DeveLancarExcecaoInvalidValue()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var act = () => conta.RealizarMovimento('C', 0);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_VALUE)
            .WithMessage("*positivo*");
    }

    [Fact]
    public void RealizarMovimento_ValorNegativo_DeveLancarExcecaoInvalidValue()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var act = () => conta.RealizarMovimento('C', -50.00m);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_VALUE)
            .WithMessage("*positivo*");
    }

    [Theory]
    [InlineData('A')]
    [InlineData('B')]
    [InlineData('X')]
    [InlineData('E')]
    [InlineData('F')]
    [InlineData('c')] // lowercase não é aceito
    [InlineData('d')] // lowercase não é aceito
    public void RealizarMovimento_TipoInvalido_DeveLancarExcecaoInvalidType(char tipoInvalido)
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var act = () => conta.RealizarMovimento(tipoInvalido, 100.00m);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_TYPE)
            .WithMessage("*Crédito*Débito*");
    }

    [Theory]
    [InlineData('C')]
    [InlineData('D')]
    public void RealizarMovimento_TiposValidos_NaoDeveLancarExcecao(char tipoValido)
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        if (tipoValido == 'D')
        {
            conta.RealizarMovimento('C', 200.00m); // Adiciona saldo para permitir débito
        }

        // Act & Assert
        var act = () => conta.RealizarMovimento(tipoValido, 50.00m);
        act.Should().NotThrow();
    }

    [Fact]
    public void RealizarMovimento_ContaInativa_DeveLancarExcecaoInactiveAccount()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.Inativar();

        // Act
        var act = () => conta.RealizarMovimento('C', 100.00m);

        // Assert
        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INACTIVE_ACCOUNT);
    }

    [Fact]
    public void CalcularSaldo_SemMovimentos_DeveRetornarZero()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var saldo = conta.CalcularSaldo();

        // Assert
        saldo.Should().Be(0.00m);
        conta.Saldo.Should().Be(0.00m);
    }

    [Fact]
    public void CalcularSaldo_ComCreditos_DeveRetornarSomaPositiva()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 100.00m);
        conta.RealizarMovimento('C', 50.00m);
        conta.RealizarMovimento('C', 75.50m);

        // Act
        var saldo = conta.CalcularSaldo();

        // Assert
        saldo.Should().Be(225.50m);
    }

    [Fact]
    public void CalcularSaldo_ComCreditosEDebitos_DeveRetornarDiferenca()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 1000.00m);
        conta.RealizarMovimento('D', 250.00m);
        conta.RealizarMovimento('C', 500.00m);
        conta.RealizarMovimento('D', 100.00m);

        // Act
        var saldo = conta.CalcularSaldo();

        // Assert
        saldo.Should().Be(1150.00m); // (1000 + 500) - (250 + 100)
    }

    [Fact]
    public void CalcularSaldo_PermiteSaldoNegativo_CasoDebitoMaiorQueCredito()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 100.00m);
        conta.RealizarMovimento('D', 150.00m);

        // Act
        var saldo = conta.CalcularSaldo();

        // Assert
        saldo.Should().Be(-50.00m);
        conta.Saldo.Should().Be(-50.00m);
    }

    [Fact]
    public void RealizarMovimento_MultiplasOperacoes_DeveManterSaldoConsistente()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        conta.RealizarMovimento('C', 1000.00m); // Saldo: 1000
        conta.RealizarMovimento('D', 200.00m);  // Saldo: 800
        conta.RealizarMovimento('C', 300.00m);  // Saldo: 1100
        conta.RealizarMovimento('D', 100.00m);  // Saldo: 1000
        conta.RealizarMovimento('C', 50.00m);   // Saldo: 1050

        // Assert
        conta.Saldo.Should().Be(1050.00m);
        conta.Movimentos.Should().HaveCount(5);
    }

    [Fact]
    public void Movimentos_IsCredito_DeveIdentificarCorretamente()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var credito = conta.RealizarMovimento('C', 100.00m);

        // Act & Assert
        credito.IsCredito().Should().BeTrue();
        credito.IsDebito().Should().BeFalse();
    }

    [Fact]
    public void Movimentos_IsDebito_DeveIdentificarCorretamente()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 200.00m);
        var debito = conta.RealizarMovimento('D', 50.00m);

        // Act & Assert
        debito.IsDebito().Should().BeTrue();
        debito.IsCredito().Should().BeFalse();
    }
}
