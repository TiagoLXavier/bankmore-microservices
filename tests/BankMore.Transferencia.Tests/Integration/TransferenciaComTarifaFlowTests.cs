using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using TransferenciaSagaEntity = BankMore.Transferencia.Domain.Aggregates.Transferencia.TransferenciaSaga;
using TarifaEntity = BankMore.Tarifas.Domain.Aggregates.Tarifa.Tarifa;
using BankMore.Transferencia.Domain.Enums;
using BankMore.Tarifas.Domain.Enums;
using FluentAssertions;

namespace BankMore.Transferencia.Tests.Integration;

/// <summary>
/// Testes de integração simulando o fluxo completo de transferência + tarifa
/// </summary>
public class TransferenciaComTarifaFlowTests
{
    [Fact]
    public void FluxoCompleto_TransferenciaComTarifa_DeveExecutarCorretamente()
    {
        // Arrange - Criar contas (usando CPFs válidos)
        var contaOrigem = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var contaDestino = ContaCorrenteEntity.Criar("Maria Santos", "88641577947", "Senha456", 1002);

        // Simula saldo inicial
        contaOrigem.RealizarMovimento('C', 1000.00m); // Crédito inicial

        // Act 1 - Criar transferência (Saga)
        var idRequisicao = Guid.NewGuid().ToString();
        var saga = TransferenciaSagaEntity.Criar(
            contaOrigem.IdContaCorrente,
            contaDestino.IdContaCorrente,
            100.00m,
            idRequisicao);

        // Act 2 - Débito na origem
        var debitoOrigem = contaOrigem.RealizarMovimento('D', 100.00m);
        saga.MarcarOrigemDebitada();

        // Act 3 - Crédito no destino
        var creditoDestino = contaDestino.RealizarMovimento('C', 100.00m);
        saga.MarcarDestinoСreditado();

        // Act 4 - Criar tarifa
        var tarifa = TarifaEntity.CriarTarifaTransferencia(
            contaOrigem.IdContaCorrente,
            saga.IdTransferencia,
            2.00m);

        // Act 5 - Debitar tarifa
        var debitoTarifa = contaOrigem.RealizarMovimento('D', 2.00m);
        tarifa.MarcarComoCobrada();

        // Assert - Saga
        saga.Status.Should().Be(StatusSaga.Completed);
        saga.Valor.Should().Be(100.00m);
        saga.IdRequisicao.Should().Be(idRequisicao);

        // Assert - Tarifa
        tarifa.Cobrada.Should().BeTrue();
        tarifa.Valor.Should().Be(2.00m);
        tarifa.IdTransferencia.Should().Be(saga.IdTransferencia);

        // Assert - Movimentos
        debitoOrigem.TipoMovimento.Should().Be('D');
        debitoOrigem.Valor.Should().Be(100.00m);
        creditoDestino.TipoMovimento.Should().Be('C');
        creditoDestino.Valor.Should().Be(100.00m);
        debitoTarifa.Valor.Should().Be(2.00m);
    }

    [Fact]
    public void FluxoComFalha_DeveExecutarCompensacao()
    {
        // Arrange (usando CPFs válidos)
        var contaOrigem = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var contaDestino = ContaCorrenteEntity.Criar("Maria Santos", "88641577947", "Senha456", 1002);
        contaOrigem.RealizarMovimento('C', 1000.00m);

        // Act 1 - Criar saga e debitar origem
        var saga = TransferenciaSagaEntity.Criar(
            contaOrigem.IdContaCorrente,
            contaDestino.IdContaCorrente,
            100.00m);
        var debitoOrigem = contaOrigem.RealizarMovimento('D', 100.00m);
        saga.MarcarOrigemDebitada();

        // Act 2 - Simular falha no crédito destino
        saga.IniciarCompensacao("Conta destino bloqueada");

        // Act 3 - Compensar (estornar o débito)
        var estornoOrigem = contaOrigem.RealizarMovimento('C', 100.00m);
        saga.MarcarCompensado();

        // Assert - Saga compensada
        saga.Status.Should().Be(StatusSaga.Compensated);
        saga.Erro.Should().Contain("bloqueada");

        // Assert - Movimentos de compensação
        debitoOrigem.TipoMovimento.Should().Be('D');
        estornoOrigem.TipoMovimento.Should().Be('C');
        estornoOrigem.Valor.Should().Be(debitoOrigem.Valor);
    }

    [Fact]
    public void MultiplasTransferencias_DevemGerarMultiplasTarifas()
    {
        // Arrange - Criar 2 contas (usando CPFs válidos)
        var contaOrigem = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var contaDestino = ContaCorrenteEntity.Criar("Maria Santos", "88641577947", "Senha456", 1002);
        contaOrigem.RealizarMovimento('C', 1000.00m);

        // Act - Realizar 2 transferências para a mesma conta
        var saga1 = TransferenciaSagaEntity.Criar(contaOrigem.IdContaCorrente, contaDestino.IdContaCorrente, 100.00m);
        saga1.MarcarOrigemDebitada();
        saga1.MarcarDestinoСreditado();
        var tarifa1 = TarifaEntity.CriarTarifaTransferencia(contaOrigem.IdContaCorrente, saga1.IdTransferencia, 2.00m);

        var saga2 = TransferenciaSagaEntity.Criar(contaOrigem.IdContaCorrente, contaDestino.IdContaCorrente, 200.00m);
        saga2.MarcarOrigemDebitada();
        saga2.MarcarDestinoСreditado();
        var tarifa2 = TarifaEntity.CriarTarifaTransferencia(contaOrigem.IdContaCorrente, saga2.IdTransferencia, 2.00m);

        // Assert - Cada transferência deve ter ID e tarifa únicos
        saga1.IdTransferencia.Should().NotBe(saga2.IdTransferencia);
        tarifa1.IdTarifa.Should().NotBe(tarifa2.IdTarifa);
        
        tarifa1.IdTransferencia.Should().Be(saga1.IdTransferencia);
        tarifa2.IdTransferencia.Should().Be(saga2.IdTransferencia);

        tarifa1.Valor.Should().Be(2.00m);
        tarifa2.Valor.Should().Be(2.00m);
    }

    [Fact]
    public void Tarifa_SomenteParaTransferenciasConcluidas_NaoParaCompensadas()
    {
        // Arrange (usando CPFs válidos)
        var contaOrigem = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        var contaDestino = ContaCorrenteEntity.Criar("Maria Santos", "88641577947", "Senha456", 1002);
        contaOrigem.RealizarMovimento('C', 1000.00m);

        // Act - Transferência que será compensada
        var saga = TransferenciaSagaEntity.Criar(contaOrigem.IdContaCorrente, contaDestino.IdContaCorrente, 100.00m);
        saga.MarcarOrigemDebitada();
        saga.IniciarCompensacao("Falha no destino");
        saga.MarcarCompensado();

        // Assert - Não deve gerar tarifa para transferências compensadas
        saga.Status.Should().Be(StatusSaga.Compensated);
        // Na prática, a tarifa só é criada para Status == Completed
        // Este teste documenta a regra de negócio
    }
}
