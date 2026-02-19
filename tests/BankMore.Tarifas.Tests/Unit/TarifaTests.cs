using TarifaEntity = BankMore.Tarifas.Domain.Aggregates.Tarifa.Tarifa;
using BankMore.Tarifas.Domain.Enums;
using FluentAssertions;

namespace BankMore.Tarifas.Tests.Unit;

public class TarifaTests
{
    [Fact]
    public void CriarTarifaTransferencia_ComDadosValidos_DeveCriar()
    {
        // Arrange
        var contaId = Guid.NewGuid().ToString();
        var transferenciaId = Guid.NewGuid().ToString();
        var valorTarifa = 2.00m; // Valor configurável via appsettings

        // Act
        var tarifa = TarifaEntity.CriarTarifaTransferencia(contaId, transferenciaId, valorTarifa);

        // Assert
        tarifa.Should().NotBeNull();
        tarifa.IdContaCorrente.Should().Be(contaId);
        tarifa.IdTransferencia.Should().Be(transferenciaId);
        tarifa.Tipo.Should().Be(TipoTarifa.Transferencia);
        tarifa.Valor.Should().Be(valorTarifa); // Valor passado como parâmetro
        tarifa.Cobrada.Should().BeFalse();
    }

    [Fact]
    public void CriarTarifaSaque_ComDadosValidos_DeveCriar()
    {
        // Arrange
        var contaId = Guid.NewGuid().ToString();
        var valorTarifa = 2.50m;

        // Act
        var tarifa = TarifaEntity.CriarTarifaSaque(contaId, valorTarifa);

        // Assert
        tarifa.Should().NotBeNull();
        tarifa.Tipo.Should().Be(TipoTarifa.Saque);
        tarifa.Valor.Should().Be(valorTarifa); // Valor passado como parâmetro
        tarifa.Cobrada.Should().BeFalse();
    }

    [Fact]
    public void MarcarComoCobrada_DeveMudarEstado()
    {
        // Arrange
        var tarifa = TarifaEntity.CriarTarifaSaque(Guid.NewGuid().ToString(), 100.00m);

        // Act
        tarifa.MarcarComoCobrada();

        // Assert
        tarifa.Cobrada.Should().BeTrue();
        tarifa.DataHoraCobranca.Should().NotBeNull();
    }

    [Fact]
    public void MarcarComoCobrada_JaCobrada_DeveLancarExcecao()
    {
        // Arrange
        var tarifa = TarifaEntity.CriarTarifaSaque(Guid.NewGuid().ToString(), 100.00m);
        tarifa.MarcarComoCobrada();

        // Act
        var act = () => tarifa.MarcarComoCobrada();

        // Assert
        act.Should().Throw<Exception>();
    }
}
