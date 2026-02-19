using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Application.DTOs;
using ContaCorrenteEntity = BankMore.ContaCorrente.Domain.Aggregates.ContaCorrente.ContaCorrente;
using BankMore.ContaCorrente.Domain.Repositories;
using BankMore.Shared.Core.Exceptions;
using BankMore.Shared.Core.Extensions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BankMore.ContaCorrente.Application.Handlers;

public class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IContaCorrenteRepository _contaRepository;
    private readonly ILogger<LoginHandler> _logger;
    private readonly string _jwtSecret;
    private readonly int _jwtExpirationMinutes;

    public LoginHandler(IContaCorrenteRepository contaRepository, ILogger<LoginHandler> logger)
    {
        _contaRepository = contaRepository;
        _logger = logger;
        _jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "BankMore_SuperSecret_Key_2024_Development_Only_Change_In_Production";
        _jwtExpirationMinutes = int.TryParse(Environment.GetEnvironmentVariable("JWT_EXPIRATION_MINUTES"), out var minutes) ? minutes : 60;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        ContaCorrenteEntity? conta = null;

        // Tenta buscar por número de conta
        if (int.TryParse(request.NumeroContaOuCpf, out var numeroConta))
        {
            conta = await _contaRepository.ObterPorNumeroAsync(numeroConta);
        }

        // Se não encontrou, tenta buscar por CPF
        if (conta == null)
        {
            var cpfLimpo = request.NumeroContaOuCpf.Replace(".", "").Replace("-", "").Trim();
            conta = await _contaRepository.ObterPorCpfAsync(cpfLimpo);
        }

        if (conta == null)
        {
            throw new DomainException(ErrorCodes.USER_UNAUTHORIZED, "Conta ou senha inválidos");
        }

        if (!conta.ValidarSenha(request.Senha))
        {
            throw new DomainException(ErrorCodes.USER_UNAUTHORIZED, "Conta ou senha inválidos");
        }

        if (!conta.Ativo)
        {
            throw DomainException.InactiveAccount();
        }

        // Gera token JWT
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtExpirationMinutes);
        var token = GerarToken(conta.Numero, conta.Cpf, conta.Nome, expiresAt);

        _logger.LogInformation("Login realizado com sucesso. Conta: {NumeroConta}, CPF: {CpfMasked}",
            conta.Numero, conta.Cpf.MaskCpf());

        return new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt
        };
    }

    private string GerarToken(int numeroConta, string cpf, string nome, DateTime expiresAt)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSecret);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("numeroConta", numeroConta.ToString()),
                new Claim("nome", nome),
                new Claim(ClaimTypes.Name, numeroConta.ToString())
                // CPF removido - dados sensíveis não devem trafegar no token
            }),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
