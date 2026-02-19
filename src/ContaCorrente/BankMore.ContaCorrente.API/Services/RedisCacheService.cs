using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace BankMore.ContaCorrente.API.Services;

/// <summary>
/// Implementação de cache distribuído usando Redis
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(5);

    public RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var cachedData = await _cache.GetStringAsync(key, cancellationToken);
            
            if (string.IsNullOrEmpty(cachedData))
            {
                _logger.LogDebug("Cache miss para chave: {Key}", key);
                return null;
            }

            _logger.LogDebug("Cache hit para chave: {Key}", key);
            return JsonSerializer.Deserialize<T>(cachedData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter valor do cache para chave: {Key}", key);
            return null; // Fallback gracioso - não quebra a aplicação
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var serializedData = JsonSerializer.Serialize(value);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
            };

            await _cache.SetStringAsync(key, serializedData, options, cancellationToken);
            _logger.LogDebug("Valor armazenado no cache. Chave: {Key}, TTL: {TTL}s", key, (expiration ?? _defaultExpiration).TotalSeconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao armazenar valor no cache. Chave: {Key}", key);
            // Não propaga exceção - cache é opcional
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
            _logger.LogDebug("Chave removida do cache: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover chave do cache: {Key}", key);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await _cache.GetStringAsync(key, cancellationToken);
            return !string.IsNullOrEmpty(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao verificar existência da chave: {Key}", key);
            return false;
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        // Nota: IDistributedCache não suporta pattern matching nativamente
        // Para implementação completa, seria necessário usar StackExchange.Redis diretamente
        _logger.LogWarning("RemoveByPatternAsync não implementado completamente para padrão: {Pattern}", pattern);
        await Task.CompletedTask;
    }
}
