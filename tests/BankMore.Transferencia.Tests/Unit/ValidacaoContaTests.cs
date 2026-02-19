using BankMore.Shared.Core.Exceptions;
using BankMore.Transferencia.Application.Services;
using FluentAssertions;

namespace BankMore.Transferencia.Tests.Unit;

public class ContaValidationResultTests
{
    [Fact]
    public void ContaValidationResult_DeveTerPropriedadesCorretas()
    {
        // Arrange & Act
        var result = new ContaValidationResult
        {
            Existe = true,
            Ativa = true,
            Mensagem = "Conta válida"
        };

        // Assert
        result.Existe.Should().BeTrue();
        result.Ativa.Should().BeTrue();
        result.Mensagem.Should().Be("Conta válida");
    }

    [Fact]
    public void ContaValidationResult_ContaInexistente_DeveIndicarNaoExiste()
    {
        // Arrange & Act
        var result = new ContaValidationResult
        {
            Existe = false,
            Ativa = false,
            Mensagem = "Conta não encontrada"
        };

        // Assert
        result.Existe.Should().BeFalse();
        result.Ativa.Should().BeFalse();
    }

    [Fact]
    public void ContaValidationResult_ContaInativa_DeveIndicarInativa()
    {
        // Arrange & Act
        var result = new ContaValidationResult
        {
            Existe = true,
            Ativa = false,
            Mensagem = "Conta está inativa"
        };

        // Assert
        result.Existe.Should().BeTrue();
        result.Ativa.Should().BeFalse();
    }
}

public class ErrorCodesTests
{
    [Fact]
    public void ErrorCodes_DeveTerConstantesCorretas()
    {
        // Assert
        ErrorCodes.INVALID_ACCOUNT.Should().Be("INVALID_ACCOUNT");
        ErrorCodes.INACTIVE_ACCOUNT.Should().Be("INACTIVE_ACCOUNT");
        ErrorCodes.INVALID_VALUE.Should().Be("INVALID_VALUE");
    }

    [Theory]
    [InlineData("INVALID_ACCOUNT", "Conta inválida")]
    [InlineData("INACTIVE_ACCOUNT", "Conta inativa")]
    [InlineData("INVALID_VALUE", "Valor inválido")]
    public void DomainException_DeveSerCriadaCorretamente(string errorCode, string message)
    {
        // Act
        var exception = new DomainException(errorCode, message);

        // Assert
        exception.ErrorCode.Should().Be(errorCode);
        exception.Message.Should().Be(message);
    }

    [Fact]
    public void DomainException_InvalidAccount_DeveUsarFactoryMethod()
    {
        // Act
        var exception = DomainException.InvalidAccount("Conta não encontrada");

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_ACCOUNT);
        exception.Message.Should().Be("Conta não encontrada");
    }

    [Fact]
    public void DomainException_InactiveAccount_DeveUsarFactoryMethod()
    {
        // Act
        var exception = DomainException.InactiveAccount("Conta está inativa");

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INACTIVE_ACCOUNT);
        exception.Message.Should().Be("Conta está inativa");
    }

    [Fact]
    public void DomainException_InvalidValue_DeveUsarFactoryMethod()
    {
        // Act
        var exception = DomainException.InvalidValue("Valor deve ser positivo");

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_VALUE);
        exception.Message.Should().Be("Valor deve ser positivo");
    }
}
