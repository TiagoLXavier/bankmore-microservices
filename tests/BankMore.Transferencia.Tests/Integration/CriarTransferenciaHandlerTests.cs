using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using BankMore.Transferencia.Application.Commands;
using BankMore.Transferencia.Application.DTOs;
using BankMore.Transferencia.Application.Handlers;
using BankMore.Transferencia.Application.Messaging;
using BankMore.Transferencia.Application.Services;
using BankMore.Transferencia.Domain.Aggregates.Transferencia;
using BankMore.Transferencia.Domain.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace BankMore.Transferencia.Tests.Integration;

public class CriarTransferenciaHandlerTests
{
    private readonly Mock<ITransferenciaRepository> _transferenciaRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IKafkaProducer> _kafkaProducerMock;
    private readonly Mock<IContaCorrenteService> _contaCorrenteServiceMock;
    private readonly Mock<ILogger<CriarTransferenciaHandler>> _loggerMock;
    private readonly CriarTransferenciaHandler _handler;

    public CriarTransferenciaHandlerTests()
    {
        _transferenciaRepositoryMock = new Mock<ITransferenciaRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _kafkaProducerMock = new Mock<IKafkaProducer>();
        _contaCorrenteServiceMock = new Mock<IContaCorrenteService>();
        _loggerMock = new Mock<ILogger<CriarTransferenciaHandler>>();

        _handler = new CriarTransferenciaHandler(
            _transferenciaRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _kafkaProducerMock.Object,
            _contaCorrenteServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ComContasValidas_DeveCriarTransferencia()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaDestino, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IdTransferencia.Should().NotBeNullOrEmpty();
        result.Status.Should().Be("Pending");

        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _kafkaProducerMock.Verify(x => x.PublishAsync(
            "transferencias-realizadas",
            It.IsAny<string>(),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ComContaOrigemInexistente_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "9999",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = false,
                Ativa = false,
                Mensagem = "Conta não encontrada"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "INVALID_ACCOUNT")
            .WithMessage("*origem não encontrada*");

        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ComContaOrigemInativa_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = false,
                Mensagem = "Conta está inativa"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "INACTIVE_ACCOUNT")
            .WithMessage("*origem está inativa*");

        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ComContaDestinoInexistente_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "9999",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaDestino, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = false,
                Ativa = false,
                Mensagem = "Conta não encontrada"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "INVALID_ACCOUNT")
            .WithMessage("*destino não encontrada*");

        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ComContaDestinoInativa_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaDestino, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = false,
                Mensagem = "Conta está inativa"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "INACTIVE_ACCOUNT")
            .WithMessage("*destino está inativa*");

        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ComIdRequisicaoDuplicado_DeveRetornarTransferenciaExistente()
    {
        // Arrange
        var idRequisicao = Guid.NewGuid().ToString();
        var transferenciaExistente = TransferenciaSaga.Criar("1001", "1002", 100.00m, idRequisicao);

        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = idRequisicao,
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(idRequisicao))
            .ReturnsAsync(transferenciaExistente);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IdTransferencia.Should().Be(transferenciaExistente.IdTransferencia);
        result.Status.Should().Be(transferenciaExistente.Status.ToString());

        // Não deve criar nova transferência
        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Never);
        _unitOfWorkMock.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        _contaCorrenteServiceMock.Verify(x => x.ValidarContaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_SemIdRequisicao_DeveCriarTransferenciaSemIdempotencia()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = string.Empty,
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = 100.00m
        };

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaOrigem, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(command.IdContaDestino, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IdTransferencia.Should().NotBeNullOrEmpty();

        // Não deve verificar idempotência
        _transferenciaRepositoryMock.Verify(x => x.ObterPorIdRequisicaoAsync(It.IsAny<string>()), Times.Never);
        _transferenciaRepositoryMock.Verify(x => x.AdicionarAsync(It.IsAny<TransferenciaSaga>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ComValorNegativo_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "1002",
            Valor = -100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "INVALID_VALUE");
    }

    [Fact]
    public async Task Handle_ComMesmaContaOrigemEDestino_DeveLancarExcecao()
    {
        // Arrange
        var command = new CriarTransferenciaCommand
        {
            IdRequisicao = Guid.NewGuid().ToString(),
            IdContaOrigem = "1001",
            IdContaDestino = "1001",
            Valor = 100.00m
        };

        _transferenciaRepositoryMock
            .Setup(x => x.ObterPorIdRequisicaoAsync(command.IdRequisicao))
            .ReturnsAsync((TransferenciaSaga?)null);

        _contaCorrenteServiceMock
            .Setup(x => x.ValidarContaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContaValidationResult
            {
                Existe = true,
                Ativa = true,
                Mensagem = "Conta válida"
            });

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == "SAME_ACCOUNT_TRANSFER")
            .WithMessage("*mesma conta*");
    }
}
