using BankMore.Tarifas.Domain.Aggregates.Tarifa;
using BankMore.Tarifas.Domain.Enums;
using FluentAssertions;

namespace BankMore.Tarifas.Tests.Unit;

public class IdempotenciaTests
{
    [Fact]
    public void CriarTarifa_MesmaTransferencia_DeveGerarIdsDiferentes()
    {
        // Arrange
        var contaId = "conta-123";
        var transferenciaId = "transf-456";
        var valorTarifa = 2.00m;

        // Act - Simula duas tentativas de criar tarifa para mesma transferência
        var tarifa1 = Tarifa.CriarTarifaTransferencia(contaId, transferenciaId, valorTarifa);
        var tarifa2 = Tarifa.CriarTarifaTransferencia(contaId, transferenciaId, valorTarifa);

        // Assert - IDs das tarifas devem ser diferentes
        tarifa1.IdTarifa.Should().NotBe(tarifa2.IdTarifa);
        
        // Mas IdTransferencia deve ser o mesmo
        tarifa1.IdTransferencia.Should().Be(transferenciaId);
        tarifa2.IdTransferencia.Should().Be(transferenciaId);
    }

    [Fact]
    public void MarcarComoCobrada_DuasVezes_DevePrevenirDuplicacao()
    {
        // Arrange
        var tarifa = Tarifa.CriarTarifaTransferencia("conta-123", "transf-456", 2.00m);
        tarifa.MarcarComoCobrada();

        // Act - Tenta cobrar novamente
        var act = () => tarifa.MarcarComoCobrada();

        // Assert - Deve lançar exceção
        act.Should().Throw<Exception>()
            .WithMessage("*já foi cobrada*");
    }

    [Fact]
    public void Tarifa_ComIdTransferencia_DevePermitirRastreamento()
    {
        // Arrange
        var contaId = "conta-123";
        var transferenciaId = "transf-unique-789";
        var valorTarifa = 2.00m;

        // Act
        var tarifa = Tarifa.CriarTarifaTransferencia(contaId, transferenciaId, valorTarifa);

        // Assert - Deve manter referência à transferência para idempotência
        tarifa.IdTransferencia.Should().Be(transferenciaId);
        tarifa.IdContaCorrente.Should().Be(contaId);
        tarifa.Tipo.Should().Be(TipoTarifa.Transferencia);
    }

    [Theory]
    [InlineData("transf-001")]
    [InlineData("transf-002")]
    [InlineData("transf-003")]
    public void CriarTarifa_DiferentesTransferencias_DevePermitir(string transferenciaId)
    {
        // Arrange
        var contaId = "conta-123";
        var valorTarifa = 2.00m;

        // Act
        var tarifa = Tarifa.CriarTarifaTransferencia(contaId, transferenciaId, valorTarifa);

        // Assert - Cada transferência deve poder ter sua tarifa
        tarifa.Should().NotBeNull();
        tarifa.IdTransferencia.Should().Be(transferenciaId);
        tarifa.Cobrada.Should().BeFalse();
    }

    [Fact]
    public void Tarifa_Cobrada_DeveTerDataHoraCobranca()
    {
        // Arrange
        var tarifa = Tarifa.CriarTarifaTransferencia("conta-123", "transf-456", 2.00m);
        var antes = DateTime.UtcNow;

        // Act
        tarifa.MarcarComoCobrada();

        // Assert
        var depois = DateTime.UtcNow;
        tarifa.DataHoraCobranca.Should().NotBeNull();
        tarifa.DataHoraCobranca.Should().BeOnOrAfter(antes);
        tarifa.DataHoraCobranca.Should().BeOnOrBefore(depois);
    }
}
