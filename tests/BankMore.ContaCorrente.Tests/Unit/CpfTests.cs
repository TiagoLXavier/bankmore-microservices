using BankMore.ContaCorrente.Domain.ValueObjects;
using BankMore.Shared.Core.Exceptions;
using FluentAssertions;

namespace BankMore.ContaCorrente.Tests.Unit;

public class CpfTests
{
    [Fact]
    public void Cpf_ComValorValido_DeveCriarComSucesso()
    {
        // Arrange - CPF válido seguindo algoritmo mod 11
        var cpfValido = "11144477735";

        // Act
        var cpf = new Cpf(cpfValido);

        // Assert
        cpf.Valor.Should().Be(cpfValido);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    public void Cpf_ComValorInvalido_DeveLancarExcecao(string cpfInvalido)
    {
        // Act
        var act = () => new Cpf(cpfInvalido);

        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cpf_DoisCpfsIguais_DeveSerIguais()
    {
        // Arrange
        var cpf1 = new Cpf("11144477735");
        var cpf2 = new Cpf("11144477735");

        // Assert
        cpf1.Should().Be(cpf2);
    }
}
