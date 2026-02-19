using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.Handlers;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using FluentAssertions;
using Moq;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;

namespace BankMore.ContaCorrente.Tests.Integration;

/// <summary>
/// Testes de integração para validar regras de movimentação em contas correntes
/// Idempotência agora é tratada pelo IdempotencyBehavior (MediatR pipeline)
/// </summary>
public class MovimentacaoContaTests
{
    private readonly Mock<IContaCorrenteRepository> _mockRepository;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;

    public MovimentacaoContaTests()
    {
        _mockRepository = new Mock<IContaCorrenteRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
    }

    [Fact]
    public async Task RealizarMovimento_DebitoPropriaConta_DevePermitir()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'D',
            Valor = 50.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync("Débito na própria conta deve ser permitido");
    }

    [Fact]
    public async Task RealizarMovimento_CreditoEmOutraConta_DevePermitir()
    {
        // Arrange
        var contaDestino = ContaCorrenteEntity.Criar("Maria Santos", "11144477735", "Senha456", 1002);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1002))
            .ReturnsAsync(contaDestino);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1002,
            TipoMovimento = 'C',
            Valor = 100.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync("Crédito em outra conta deve ser permitido");
        contaDestino.Saldo.Should().Be(100.00m);
    }

    [Fact]
    public async Task RealizarMovimento_ValorNegativo_DeveLancarExcecao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'C',
            Valor = -50.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*positivo*");
    }

    [Fact]
    public async Task RealizarMovimento_TipoInvalido_DeveLancarExcecao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'X', // Tipo inválido
            Valor = 50.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_TYPE);
    }

    [Fact]
    public async Task RealizarMovimento_ContaInativa_DeveLancarExcecao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.Inativar();
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'C',
            Valor = 50.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INACTIVE_ACCOUNT);
    }

    [Fact]
    public async Task RealizarMovimento_ContaInexistente_DeveLancarExcecao()
    {
        // Arrange
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(It.IsAny<int>()))
            .ReturnsAsync((ContaCorrenteEntity?)null);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        var command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 9999,
            TipoMovimento = 'C',
            Valor = 50.00m
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_ACCOUNT);
    }

    [Fact]
    public async Task RealizarMovimento_MultiplaMovimentacao_DeveSomarSaldoCorretamente()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new RealizarMovimentoHandler(
            _mockRepository.Object,
            _mockUnitOfWork.Object);

        // Act & Assert
        // Crédito de 100
        var creditoCommand = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'C',
            Valor = 100.00m
        };
        await handler.Handle(creditoCommand, CancellationToken.None);
        conta.Saldo.Should().Be(100.00m);

        // Débito de 30
        var debitoCommand = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'D',
            Valor = 30.00m
        };
        await handler.Handle(debitoCommand, CancellationToken.None);
        conta.Saldo.Should().Be(70.00m);

        // Crédito de 50
        var credito2Command = new RealizarMovimentoCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            NumeroConta = 1001,
            TipoMovimento = 'C',
            Valor = 50.00m
        };
        await handler.Handle(credito2Command, CancellationToken.None);
        conta.Saldo.Should().Be(120.00m);
    }
}
