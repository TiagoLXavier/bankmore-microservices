using BankMore.Shared.Core.Extensions;
using FluentAssertions;
using Xunit;

namespace BankMore.ContaCorrente.Tests.Unit;

public class SensitiveDataSecurityTests
{
    [Theory]
    [InlineData("12345678901", "123.***.***-01")]
    [InlineData("123.456.789-01", "123.***.***-01")]
    [InlineData("111.222.333-44", "111.***.***-44")]
    public void MaskCpf_DeveOcultarDigitosCentrais(string cpf, string esperado)
    {
        // Act
        var resultado = cpf.MaskCpf();

        // Assert
        resultado.Should().Be(esperado);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public void MaskCpf_CpfInvalido_DeveRetornarAsteriscos(string cpf)
    {
        // Act
        var resultado = cpf.MaskCpf();

        // Assert
        resultado.Should().Be("***");
    }

    [Fact]
    public void MaskCpf_CpfComTamanhoInvalido_DeveRetornarAsteriscos()
    {
        // Arrange
        var cpf = "123456789"; // Menos de 11 dígitos

        // Act
        var resultado = cpf.MaskCpf();

        // Assert
        resultado.Should().Be("***");
    }

    [Theory]
    [InlineData("12345", "****2345")]
    [InlineData("123456", "****3456")]
    [InlineData("1234567890", "****7890")]
    public void MaskAccountNumber_DeveMostrarApenas4UltimosDigitos(string numeroConta, string esperado)
    {
        // Act
        var resultado = numeroConta.MaskAccountNumber();

        // Assert
        resultado.Should().Be(esperado);
    }

    [Fact]
    public void MaskedLogData_CreateSafeLogObject_DeveCriarObjetoComCpfMascarado()
    {
        // Arrange
        var cpf = "12345678901";
        var nome = "João Silva";
        var numeroConta = 12345;

        // Act
        var logObject = SensitiveDataExtensions.MaskedLogData.CreateSafeLogObject(cpf, nome, numeroConta);

        // Assert
        var objType = logObject.GetType();
        var cpfMasked = objType.GetProperty("CpfMasked")?.GetValue(logObject)?.ToString();
        var logNome = objType.GetProperty("Nome")?.GetValue(logObject)?.ToString();
        var logNumeroConta = objType.GetProperty("NumeroConta")?.GetValue(logObject);

        cpfMasked.Should().Be("123.***.***-01");
        logNome.Should().Be(nome);
        logNumeroConta.Should().Be(numeroConta);
    }

    [Fact]
    public void MaskCpf_NaoDeveExporDadosSensiveisCompletos()
    {
        // Arrange
        var cpfReal = "12345678901";

        // Act
        var cpfMascarado = cpfReal.MaskCpf();

        // Assert
        cpfMascarado.Should().NotContain("456"); // Dígitos do meio
        cpfMascarado.Should().NotContain("789"); // Dígitos do meio
        cpfMascarado.Should().Contain("123"); // Primeiros 3
        cpfMascarado.Should().Contain("01");  // Últimos 2
        cpfMascarado.Should().Contain("***"); // Parte mascarada
    }

    [Fact]
    public void MaskCpf_DeveFuncionarComCpfFormatado()
    {
        // Arrange
        var cpfFormatado = "123.456.789-01";

        // Act
        var resultado = cpfFormatado.MaskCpf();

        // Assert
        resultado.Should().Be("123.***.***-01");
    }
}
