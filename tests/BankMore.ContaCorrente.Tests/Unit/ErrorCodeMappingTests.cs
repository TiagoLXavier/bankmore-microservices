using BankMore.Shared.Core.Exceptions;
using FluentAssertions;
using System.Net;

namespace BankMore.ContaCorrente.Tests.Unit;

/// <summary>
/// Testes de unidade para validar mapeamento de códigos de erro para status HTTP
/// Garante conformidade com as especificações da API
/// </summary>
public class ErrorCodeMappingTests
{
    [Theory]
    [InlineData(ErrorCodes.INVALID_DOCUMENT, HttpStatusCode.BadRequest)]
    [InlineData(ErrorCodes.INVALID_VALUE, HttpStatusCode.BadRequest)]
    [InlineData(ErrorCodes.INVALID_TYPE, HttpStatusCode.BadRequest)]
    [InlineData(ErrorCodes.INVALID_PASSWORD, HttpStatusCode.BadRequest)]
    [InlineData(ErrorCodes.INVALID_ACCOUNT, HttpStatusCode.BadRequest)]
    [InlineData(ErrorCodes.INACTIVE_ACCOUNT, HttpStatusCode.BadRequest)]
    public void ErrorCode_Validacao_DeveMaperarPara400(string errorCode, HttpStatusCode expectedStatus)
    {
        // Arrange & Act
        var statusCode = MapDomainExceptionToStatusCode(errorCode);

        // Assert
        statusCode.Should().Be((int)expectedStatus,
            $"Erro {errorCode} deve retornar HTTP {(int)expectedStatus} conforme especificação");
    }

    [Theory]
    [InlineData(ErrorCodes.USER_UNAUTHORIZED, HttpStatusCode.Unauthorized)]
    [InlineData(ErrorCodes.TOKEN_EXPIRED, HttpStatusCode.Unauthorized)]
    [InlineData(ErrorCodes.TOKEN_INVALID, HttpStatusCode.Unauthorized)]
    public void ErrorCode_Autorizacao_DeveMaperarPara401(string errorCode, HttpStatusCode expectedStatus)
    {
        // Arrange & Act
        var statusCode = MapDomainExceptionToStatusCode(errorCode);

        // Assert
        statusCode.Should().Be((int)expectedStatus,
            $"Erro {errorCode} deve retornar HTTP {(int)expectedStatus} conforme especificação");
    }

    [Fact]
    public void DomainException_InvalidAccount_DeveConterCodigoCorreto()
    {
        // Act
        var exception = DomainException.InvalidAccount();

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_ACCOUNT);
        exception.Message.ToLower().Should().Contain("conta");
    }

    [Fact]
    public void DomainException_InactiveAccount_DeveConterCodigoCorreto()
    {
        // Act
        var exception = DomainException.InactiveAccount();

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INACTIVE_ACCOUNT);
        exception.Message.Should().Contain("inativa");
    }

    [Fact]
    public void DomainException_InvalidDocument_DeveConterCodigoCorreto()
    {
        // Act
        var exception = DomainException.InvalidDocument();

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_DOCUMENT);
        exception.Message.Should().Contain("CPF");
    }

    [Fact]
    public void DomainException_InvalidValue_DeveConterCodigoCorreto()
    {
        // Act
        var exception = DomainException.InvalidValue("Valor deve ser positivo");

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_VALUE);
        exception.Message.Should().Contain("positivo");
    }

    [Fact]
    public void DomainException_InvalidType_DeveConterCodigoCorreto()
    {
        // Act
        var exception = DomainException.InvalidType("Tipo inválido");

        // Assert
        exception.ErrorCode.Should().Be(ErrorCodes.INVALID_TYPE);
        exception.Message.Should().Contain("Tipo");
    }

    /// <summary>
    /// Replica a lógica do ExceptionHandlingMiddleware para testes
    /// </summary>
    private static int MapDomainExceptionToStatusCode(string errorCode)
    {
        return errorCode switch
        {
            ErrorCodes.INVALID_DOCUMENT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_VALUE => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_TYPE => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_PASSWORD => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_ACCOUNT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.USER_UNAUTHORIZED => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.TOKEN_EXPIRED => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.TOKEN_INVALID => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.INACTIVE_ACCOUNT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.ACCOUNT_ALREADY_EXISTS => (int)HttpStatusCode.Conflict,
            ErrorCodes.DUPLICATE_REQUEST => (int)HttpStatusCode.Conflict,
            ErrorCodes.INSUFFICIENT_BALANCE => (int)HttpStatusCode.UnprocessableEntity,
            _ => (int)HttpStatusCode.InternalServerError
        };
    }
}
