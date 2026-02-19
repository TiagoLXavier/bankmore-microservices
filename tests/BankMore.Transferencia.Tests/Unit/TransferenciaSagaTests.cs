using TransferenciaSagaEntity = BankMore.Transferencia.Domain.Aggregates.Transferencia.TransferenciaSaga;
using BankMore.Transferencia.Domain.Enums;
using FluentAssertions;

namespace BankMore.Transferencia.Tests.Unit;

public class TransferenciaSagaTests
{
    [Fact]
    public void Criar_ComDadosValidos_DeveCriarSaga()
    {
        // Arrange
        var contaOrigemId = Guid.NewGuid().ToString();
        var contaDestinoId = Guid.NewGuid().ToString();
        var valor = 100.00m;

        // Act
        var saga = TransferenciaSagaEntity.Criar(contaOrigemId, contaDestinoId, valor);

        // Assert
        saga.Should().NotBeNull();
        saga.IdContaCorrenteOrigem.Should().Be(contaOrigemId);
        saga.IdContaCorrenteDestino.Should().Be(contaDestinoId);
        saga.Valor.Should().Be(valor);
        saga.Status.Should().Be(StatusSaga.Pending);
        saga.IdRequisicao.Should().BeNull();
    }

    [Fact]
    public void Criar_ComIdRequisicao_DeveArmazenarIdRequisicao()
    {
        // Arrange
        var contaOrigemId = Guid.NewGuid().ToString();
        var contaDestinoId = Guid.NewGuid().ToString();
        var valor = 100.00m;
        var idRequisicao = Guid.NewGuid().ToString();

        // Act
        var saga = TransferenciaSagaEntity.Criar(contaOrigemId, contaDestinoId, valor, idRequisicao);

        // Assert
        saga.Should().NotBeNull();
        saga.IdRequisicao.Should().Be(idRequisicao);
        saga.IdContaCorrenteOrigem.Should().Be(contaOrigemId);
        saga.IdContaCorrenteDestino.Should().Be(contaDestinoId);
        saga.Valor.Should().Be(valor);
    }

    [Fact]
    public void Criar_ComMesmaContaOrigemEDestino_DeveLancarExcecao()
    {
        // Arrange
        var contaId = Guid.NewGuid().ToString();
        var valor = 100.00m;

        // Act
        var act = () => TransferenciaSagaEntity.Criar(contaId, contaId, valor);

        // Assert
        act.Should().Throw<Exception>().WithMessage("*mesma conta*");
    }

    [Fact]
    public void MarcarOrigemDebitada_DeveAlterarStatus()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);

        // Act
        saga.MarcarOrigemDebitada();

        // Assert
        saga.Status.Should().Be(StatusSaga.Debited);
    }

    [Fact]
    public void MarcarDestinoCreditado_DeveAlterarStatus()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);
        saga.MarcarOrigemDebitada();

        // Act
        saga.MarcarDestinoСreditado();

        // Assert
        saga.Status.Should().Be(StatusSaga.Completed);
    }

    [Fact]
    public void MarcarFalha_DeveAlterarStatusEGuardarMotivo()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);
        var motivoFalha = "Saldo insuficiente";

        // Act
        saga.MarcarFalha(motivoFalha);

        // Assert
        saga.Status.Should().Be(StatusSaga.Failed);
        saga.Erro.Should().Be(motivoFalha);
    }

    [Fact]
    public void SagaCompleta_DeveSeguirFluxoCorreto()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);

        // Act & Assert
        saga.Status.Should().Be(StatusSaga.Pending);

        saga.MarcarOrigemDebitada();
        saga.Status.Should().Be(StatusSaga.Debited);

        saga.MarcarDestinoСreditado();
        saga.Status.Should().Be(StatusSaga.Completed);
    }

    [Fact]
    public void IniciarCompensacao_AposDebito_DeveIniciarCompensacao()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);
        saga.MarcarOrigemDebitada();

        // Act
        saga.IniciarCompensacao("Falha ao creditar destino");

        // Assert
        saga.Status.Should().Be(StatusSaga.Compensating);
        saga.Erro.Should().Be("Falha ao creditar destino");
    }

    [Fact]
    public void MarcarCompensado_AposCompensacao_DeveMarcarComoCompensado()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);
        saga.MarcarOrigemDebitada();
        saga.IniciarCompensacao("Falha no destino");

        // Act
        saga.MarcarCompensado();

        // Assert
        saga.Status.Should().Be(StatusSaga.Compensated);
    }

    [Fact]
    public void FluxoCompensacao_DeveExecutarCorretamente()
    {
        // Arrange
        var saga = TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            100.00m);

        // Act & Assert - Fluxo normal até débito
        saga.MarcarOrigemDebitada();
        saga.Status.Should().Be(StatusSaga.Debited);

        // Simula falha no crédito - inicia compensação
        saga.IniciarCompensacao("Conta destino inválida");
        saga.Status.Should().Be(StatusSaga.Compensating);
        saga.Erro.Should().Contain("Conta destino inválida");

        // Completa compensação (rollback do débito)
        saga.MarcarCompensado();
        saga.Status.Should().Be(StatusSaga.Compensated);
    }

    [Fact]
    public void Criar_ComValorZero_DeveLancarExcecao()
    {
        // Arrange & Act
        var act = () => TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            0m);

        // Assert
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void Criar_ComValorNegativo_DeveLancarExcecao()
    {
        // Arrange & Act
        var act = () => TransferenciaSagaEntity.Criar(
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            -100m);

        // Assert
        act.Should().Throw<Exception>();
    }
}
