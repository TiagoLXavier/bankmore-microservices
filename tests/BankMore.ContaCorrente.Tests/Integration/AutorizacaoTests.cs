using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.Handlers;
using BankMore.ContaCorrente.Application.Queries;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Data;
using BankMore.Shared.Core.Exceptions;
using FluentAssertions;
using Moq;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;

namespace BankMore.ContaCorrente.Tests.Integration;

/// <summary>
/// Testes de integração para validar regras de autenticação e autorização
/// </summary>
public class AutorizacaoTests
{
    private readonly Mock<IContaCorrenteRepository> _mockRepository;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;

    public AutorizacaoTests()
    {
        _mockRepository = new Mock<IContaCorrenteRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
    }

    [Fact]
    public async Task Login_ComCpfValido_DeveRetornarToken()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorCpfAsync("11144477735"))
            .ReturnsAsync(conta);

        var handler = new LoginHandler(_mockRepository.Object, Mock.Of<Microsoft.Extensions.Logging.ILogger<LoginHandler>>());

        var command = new LoginCommand
        {
            NumeroContaOuCpf = "11144477735",
            Senha = "Senha123"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_ComNumeroConta_DeveRetornarToken()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new LoginHandler(_mockRepository.Object, Mock.Of<Microsoft.Extensions.Logging.ILogger<LoginHandler>>());

        var command = new LoginCommand
        {
            NumeroContaOuCpf = "1001",
            Senha = "Senha123"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_ComSenhaIncorreta_DeveLancarExcecaoUserUnauthorized()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "SenhaCorreta", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new LoginHandler(_mockRepository.Object, Mock.Of<Microsoft.Extensions.Logging.ILogger<LoginHandler>>());

        var command = new LoginCommand
        {
            NumeroContaOuCpf = "1001",
            Senha = "SenhaErrada"
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.USER_UNAUTHORIZED &&
                       e.Message.Contains("inválidos"));
    }

    [Fact]
    public async Task Login_ContaInexistente_DeveLancarExcecaoUserUnauthorized()
    {
        // Arrange
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(It.IsAny<int>()))
            .ReturnsAsync((ContaCorrenteEntity?)null);
        
        _mockRepository.Setup(r => r.ObterPorCpfAsync(It.IsAny<string>()))
            .ReturnsAsync((ContaCorrenteEntity?)null);

        var handler = new LoginHandler(_mockRepository.Object, Mock.Of<Microsoft.Extensions.Logging.ILogger<LoginHandler>>());

        var command = new LoginCommand
        {
            NumeroContaOuCpf = "9999",
            Senha = "Senha123"
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.USER_UNAUTHORIZED);
    }

    [Fact]
    public async Task Login_ContaInativa_DeveLancarExcecaoInactiveAccount()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.Inativar();
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new LoginHandler(_mockRepository.Object, Mock.Of<Microsoft.Extensions.Logging.ILogger<LoginHandler>>());

        var command = new LoginCommand
        {
            NumeroContaOuCpf = "1001",
            Senha = "Senha123"
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INACTIVE_ACCOUNT);
    }

    [Fact]
    public async Task InativarConta_ComSenhaCorreta_DeveInativar()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new InativarContaHandler(_mockRepository.Object, _mockUnitOfWork.Object);

        var command = new InativarContaCommand
        {
            NumeroConta = 1001,
            Senha = "Senha123"
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        conta.Ativo.Should().BeFalse();
    }

    [Fact]
    public async Task InativarConta_ComSenhaIncorreta_DeveLancarExcecao()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "SenhaCorreta", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new InativarContaHandler(_mockRepository.Object, _mockUnitOfWork.Object);

        var command = new InativarContaCommand
        {
            NumeroConta = 1001,
            Senha = "SenhaErrada"
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.USER_UNAUTHORIZED);
    }

    [Fact]
    public async Task InativarConta_ContaInexistente_DeveLancarExcecaoInvalidAccount()
    {
        // Arrange
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(It.IsAny<int>()))
            .ReturnsAsync((ContaCorrenteEntity?)null);

        var handler = new InativarContaHandler(_mockRepository.Object, _mockUnitOfWork.Object);

        var command = new InativarContaCommand
        {
            NumeroConta = 9999,
            Senha = "Senha123"
        };

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_ACCOUNT);
    }

    [Fact]
    public async Task ConsultarSaldo_ContaAtiva_DeveRetornarSaldo()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.RealizarMovimento('C', 500.00m);
        conta.RealizarMovimento('D', 100.00m);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new ConsultarSaldoHandler(_mockRepository.Object);

        var query = new ConsultarSaldoQuery { NumeroConta = 1001 };

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.NumeroConta.Should().Be(1001);
        result.NomeTitular.Should().Be("João Silva");
        result.Saldo.Should().Be(400.00m);
        result.DataHoraConsulta.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ConsultarSaldo_SemMovimentacoes_DeveRetornarZero()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new ConsultarSaldoHandler(_mockRepository.Object);

        var query = new ConsultarSaldoQuery { NumeroConta = 1001 };

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Saldo.Should().Be(0.00m);
    }

    [Fact]
    public async Task ConsultarSaldo_ContaInativa_DeveLancarExcecaoInactiveAccount()
    {
        // Arrange
        var conta = ContaCorrenteEntity.Criar("João Silva", "11144477735", "Senha123", 1001);
        conta.Inativar();
        
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(1001))
            .ReturnsAsync(conta);

        var handler = new ConsultarSaldoHandler(_mockRepository.Object);

        var query = new ConsultarSaldoQuery { NumeroConta = 1001 };

        // Act
        var act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INACTIVE_ACCOUNT);
    }

    [Fact]
    public async Task ConsultarSaldo_ContaInexistente_DeveLancarExcecaoInvalidAccount()
    {
        // Arrange
        _mockRepository.Setup(r => r.ObterPorNumeroAsync(It.IsAny<int>()))
            .ReturnsAsync((ContaCorrenteEntity?)null);

        var handler = new ConsultarSaldoHandler(_mockRepository.Object);

        var query = new ConsultarSaldoQuery { NumeroConta = 9999 };

        // Act
        var act = async () => await handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.ErrorCode == ErrorCodes.INVALID_ACCOUNT);
    }
}
