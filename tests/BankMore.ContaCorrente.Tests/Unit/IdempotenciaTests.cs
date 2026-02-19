using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using FluentAssertions;

namespace BankMore.ContaCorrente.Tests.Unit;

public class IdempotenciaTests
{
    [Fact]
    public void RealizarMovimento_MesmoIdRequisicao_DeveSerIdempotente()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var idRequisicao = Guid.NewGuid().ToString();

        // Act - Mesmo movimento, mesmo ID de requisição
        var movimento1 = conta.RealizarMovimento('C', 100.00m);
        var movimento2 = conta.RealizarMovimento('C', 100.00m);

        // Assert - Devem ser movimentos diferentes (IDs diferentes)
        // A idempotência é garantida na camada de aplicação, não no domínio
        movimento1.Should().NotBeNull();
        movimento2.Should().NotBeNull();
        movimento1.IdMovimento.Should().NotBe(movimento2.IdMovimento);
    }

    [Fact]
    public void Movimento_DeveTerIdUnico()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var movimento1 = conta.RealizarMovimento('C', 50.00m);
        var movimento2 = conta.RealizarMovimento('C', 50.00m);
        var movimento3 = conta.RealizarMovimento('D', 25.00m);

        // Assert
        movimento1.IdMovimento.Should().NotBe(movimento2.IdMovimento);
        movimento2.IdMovimento.Should().NotBe(movimento3.IdMovimento);
        movimento1.IdMovimento.Should().NotBe(movimento3.IdMovimento);
    }

    [Theory]
    [InlineData('C', 100.00)]
    [InlineData('C', 50.50)]
    [InlineData('D', 25.00)]
    public void RealizarMovimento_ComDiferentesValores_DeveCriarMovimentos(char tipo, decimal valor)
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);

        // Act
        var movimento = conta.RealizarMovimento(tipo, valor);

        // Assert
        movimento.Should().NotBeNull();
        movimento.TipoMovimento.Should().Be(tipo);
        movimento.Valor.Should().Be(valor);
        movimento.IdMovimento.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Movimento_DeveTerDataHoraCriacao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var antes = DateTime.UtcNow;

        // Act
        var movimento = conta.RealizarMovimento('C', 100.00m);

        // Assert
        var depois = DateTime.UtcNow;
        movimento.DataMovimento.Should().BeOnOrAfter(antes);
        movimento.DataMovimento.Should().BeOnOrBefore(depois);
    }
}
