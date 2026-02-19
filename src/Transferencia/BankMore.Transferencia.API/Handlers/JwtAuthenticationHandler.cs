using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BankMore.Transferencia.API.Handlers;

public class JwtAuthenticationHandler : DelegatingHandler
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<JwtAuthenticationHandler> _logger;

    public JwtAuthenticationHandler(IConfiguration configuration, ILogger<JwtAuthenticationHandler> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = GenerateServiceToken();
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        // Adiciona header para autenticação de serviço (usado em endpoints específicos)
        var jwtSecret = _configuration["JWT_SECRET"] ?? "BankMore_SuperSecret_Key_2024_Development_Only_Change_In_Production";
        request.Headers.Add("X-Service-Auth", jwtSecret);

        _logger.LogDebug("Token JWT e X-Service-Auth adicionados à requisição para {Uri}", request.RequestUri);

        return await base.SendAsync(request, cancellationToken);
    }

    private string GenerateServiceToken()
    {
        var jwtSecret = _configuration["JWT_SECRET"] ?? "BankMore_SuperSecret_Key_2024_Development_Only_Change_In_Production";
        var key = Encoding.ASCII.GetBytes(jwtSecret);

        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, "TransferenciaService"),
                new Claim(ClaimTypes.Role, "Service"),
                new Claim("numeroConta", "0") // Conta especial para serviços internos
            }),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
