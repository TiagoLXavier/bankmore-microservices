using BankMore.ContaCorrente.API.Services;
using BankMore.ContaCorrente.Application.Commands;
using BankMore.ContaCorrente.Domain.Repositories;
using MediatR;
using System.Text.Json;

namespace BankMore.ContaCorrente.API.Behaviors;

/// <summary>
/// Behavior do MediatR para implementar idempotência usando Redis + Banco
/// Verifica Redis primeiro (rápido), depois banco como fallback (integridade)
/// </summary>
public class IdempotencyBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheService _cache;
    private readonly IIdempotenciaRepository _idempotenciaRepository;
    private readonly ILogger<IdempotencyBehavior<TRequest, TResponse>> _logger;

    public IdempotencyBehavior(
        ICacheService cache, 
        IIdempotenciaRepository idempotenciaRepository,
        ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _idempotenciaRepository = idempotenciaRepository;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Verifica se o request tem IdRequisicao
        var idRequisicao = GetIdRequisicao(request);
        
        if (string.IsNullOrEmpty(idRequisicao))
        {
            // Sem IdRequisicao, continua normalmente
            return await next();
        }

        var cacheKey = $"idempotency:{typeof(TRequest).Name}:{idRequisicao}";

        // 1. Verifica cache Redis primeiro (mais rápido)
        var cachedResponse = await _cache.GetAsync<CachedResponse<TResponse>>(cacheKey, cancellationToken);
        
        if (cachedResponse != null)
        {
            _logger.LogInformation(
                "Requisição duplicada detectada no cache - IdRequisicao: {IdRequisicao}, Tipo: {RequestType}", 
                idRequisicao, typeof(TRequest).Name);
            
            return cachedResponse.Response;
        }

        // 2. Se não encontrou no cache, verifica no banco (fallback para integridade)
        var existeNoBanco = await _idempotenciaRepository.ExisteAsync(idRequisicao);
        
        if (existeNoBanco)
        {
            _logger.LogWarning(
                "Requisição duplicada detectada no banco (cache expirado) - IdRequisicao: {IdRequisicao}, Tipo: {RequestType}", 
                idRequisicao, typeof(TRequest).Name);
            
            // Tenta recuperar resultado do banco se disponível
            var resultadoBanco = await _idempotenciaRepository.ObterResultadoAsync(idRequisicao);
            if (!string.IsNullOrEmpty(resultadoBanco))
            {
                try
                {
                    var responseFromDb = JsonSerializer.Deserialize<CachedResponse<TResponse>>(resultadoBanco);
                    if (responseFromDb != null)
                    {
                        // Re-cacheia no Redis para próximas chamadas
                        await _cache.SetAsync(cacheKey, responseFromDb, TimeSpan.FromMinutes(10), cancellationToken);
                        return responseFromDb.Response;
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Não foi possível deserializar resultado do banco para IdRequisicao: {IdRequisicao}", idRequisicao);
                }
            }
            
            // Se não conseguiu recuperar resultado, retorna Unit (para comandos) ou lança exceção
            _logger.LogWarning("Resultado não disponível no banco, mas requisição já foi processada: {IdRequisicao}", idRequisicao);
            return default!; // Retorna resposta vazia para evitar reprocessamento
        }

        // 3. Não encontrou em nenhum lugar, processa a requisição
        var response = await next();

        // 4. Armazena resultado no cache Redis (10 minutos - rápido acesso)
        var cachedResult = new CachedResponse<TResponse> { Response = response };
        await _cache.SetAsync(cacheKey, cachedResult, TimeSpan.FromMinutes(10), cancellationToken);

        // 5. Armazena no banco para auditoria permanente e fallback
        try
        {
            var responseJson = JsonSerializer.Serialize(cachedResult);
            await _idempotenciaRepository.ArmazenarAsync(
                idRequisicao, 
                typeof(TRequest).Name, 
                responseJson,
                "success");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao armazenar idempotência no banco - IdRequisicao: {IdRequisicao}", idRequisicao);
            // Não falha a requisição por erro de auditoria
        }

        _logger.LogDebug(
            "Resposta cacheada (Redis + Banco) para idempotência - IdRequisicao: {IdRequisicao}, Tipo: {RequestType}", 
            idRequisicao, typeof(TRequest).Name);

        return response;
    }

    private string? GetIdRequisicao(TRequest request)
    {
        // Verifica propriedades conhecidas que contêm IdRequisicao
        var property = typeof(TRequest).GetProperty("IdRequisicao");
        if (property != null && property.PropertyType == typeof(string))
        {
            return property.GetValue(request) as string;
        }

        return null;
    }

    private class CachedResponse<T>
    {
        public T Response { get; set; } = default!;
    }
}
