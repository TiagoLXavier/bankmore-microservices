using System.Net.Http.Json;
using BankMore.Transferencia.Application.Services;

namespace BankMore.Transferencia.API.Services;

public class ContaCorrenteService : IContaCorrenteService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ContaCorrenteService> _logger;

    public ContaCorrenteService(HttpClient httpClient, ILogger<ContaCorrenteService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> DebitarAsync(string idConta, decimal valor, string descricao, CancellationToken cancellationToken = default)
    {
        try
        {
            // IdRequisicao único baseado na descrição para garantir idempotência
            var idRequisicao = $"{descricao.Replace(" ", "-")}-debit-{idConta}";

            var request = new
            {
                valor,
                descricao,
                idRequisicao
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"/api/contas/{idConta}/debitar",
                request,
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Débito realizado com sucesso. Conta: {IdConta}, Valor: {Valor}", idConta, valor);
                return true;
            }

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Falha ao debitar conta {IdConta}. Status: {Status}, Error: {Error}",
                idConta, response.StatusCode, error);

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao debitar conta {IdConta}", idConta);
            return false;
        }
    }

    public async Task<bool> CreditarAsync(string idConta, decimal valor, string descricao, CancellationToken cancellationToken = default)
    {
        try
        {
            // IdRequisicao único baseado na descrição para garantir idempotência
            var idRequisicao = $"{descricao.Replace(" ", "-")}-credit-{idConta}";

            var request = new
            {
                valor,
                descricao,
                idRequisicao
            };

            var response = await _httpClient.PostAsJsonAsync(
                $"/api/contas/{idConta}/creditar",
                request,
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Crédito realizado com sucesso. Conta: {IdConta}, Valor: {Valor}", idConta, valor);
                return true;
            }

            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Falha ao creditar conta {IdConta}. Status: {Status}, Error: {Error}",
                idConta, response.StatusCode, error);

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao creditar conta {IdConta}", idConta);
            return false;
        }
    }

    public async Task<ContaValidationResult> ValidarContaAsync(string idConta, CancellationToken cancellationToken = default)
    {
        try
        {
            // Cria requisição com header de autenticação de serviço
            var request = new HttpRequestMessage(HttpMethod.Get, $"/api/contas/{idConta}/validar");
            
            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var validacao = await response.Content.ReadFromJsonAsync<ValidacaoContaDto>(cancellationToken);
                
                if (validacao != null)
                {
                    _logger.LogInformation(
                        "Conta {IdConta} validada - Existe: {Existe}, Ativa: {Ativa}", 
                        idConta, validacao.Existe, validacao.Ativa);

                    return new ContaValidationResult
                    {
                        Existe = validacao.Existe,
                        Ativa = validacao.Ativa,
                        Mensagem = validacao.Existe 
                            ? (validacao.Ativa ? "Conta válida" : "Conta inativa") 
                            : "Conta não encontrada"
                    };
                }
            }

            _logger.LogWarning("Falha ao validar conta {IdConta}. Status: {Status}",
                idConta, response.StatusCode);

            return new ContaValidationResult
            {
                Existe = false,
                Ativa = false,
                Mensagem = $"Erro ao validar conta: {response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao validar conta {IdConta}", idConta);
            return new ContaValidationResult
            {
                Existe = false,
                Ativa = false,
                Mensagem = $"Erro ao validar conta: {ex.Message}"
            };
        }
    }
}

internal class ValidacaoContaDto
{
    public bool Existe { get; set; }
    public bool Ativa { get; set; }
    public int NumeroConta { get; set; }
}
