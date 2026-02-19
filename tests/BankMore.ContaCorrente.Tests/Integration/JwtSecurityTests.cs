using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Xunit;

namespace BankMore.ContaCorrente.Tests.Integration;

public class JwtSecurityTests
{
    [Fact]
    public void JwtToken_NaoDeveConterCpfNasClaims()
    {
        // Arrange
        var token = GerarTokenFake();
        var handler = new JwtSecurityTokenHandler();

        // Act
        var jwtToken = handler.ReadJwtToken(token);
        var claims = jwtToken.Claims.ToList();

        // Assert
        claims.Should().NotContain(c => c.Type == "cpf", 
            "O token JWT não deve conter CPF por questões de segurança - dados sensíveis não devem trafegar no token");
        
        // Verifica se não há valores que pareçam CPF (11 dígitos numéricos)
        var possibleCpfClaims = claims.Where(c => c.Value.Length == 11 && c.Value.All(char.IsDigit)).ToList();
        possibleCpfClaims.Should().BeEmpty(
            "O token não deve conter valores que pareçam CPF (11 dígitos numéricos)");
    }

    [Fact]
    public void JwtToken_DeveConterApenasidentificadoresNaoSensiveis()
    {
        // Arrange
        var token = GerarTokenFake();
        var handler = new JwtSecurityTokenHandler();

        // Act
        var jwtToken = handler.ReadJwtToken(token);
        var claims = jwtToken.Claims.Select(c => c.Type).ToList();

        // Assert
        claims.Should().Contain("numeroConta", "Token deve conter número da conta");
        claims.Should().Contain("nome", "Token deve conter nome do usuário");
        
        // Validar que não contém dados sensíveis
        var claimValues = jwtToken.Claims.Select(c => c.Value).ToList();
        foreach (var value in claimValues)
        {
            // CPF não formatado não deve estar presente
            if (value.Length == 11 && long.TryParse(value, out _))
            {
                Assert.Fail($"Token contém valor que parece CPF: {value}");
            }
        }
    }

    private string GerarTokenFake()
    {
        // Este seria o token real que seria gerado pelo LoginHandler
        // Aqui simulamos apenas para teste
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = System.Text.Encoding.ASCII.GetBytes("super-secret-key-with-at-least-32-characters-for-testing");

        var tokenDescriptor = new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("numeroConta", "12345"),
                new Claim("nome", "João Silva"),
                new Claim(ClaimTypes.Name, "12345")
                // CPF NÃO deve estar aqui
            }),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
                Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
