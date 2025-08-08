using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace PrftAIChallenge.Infrastructure.Cache;

public class CacheStore(IDistributedCache client, ILogger<CacheStore> logger) : ICacheStore
{
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
    };
    
    public async Task<T?> GetAsync<T>(string key, CancellationToken ctx)
    {
        var json = await client.GetStringAsync(key, ctx);
        return string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize<T>(json, _serializerOptions);
    }

    public async Task SetAsync<T>(string key, T value, CancellationToken ctx, TimeSpan? expiration = null)
    {
        var json = JsonSerializer.Serialize(value, _serializerOptions);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        };

        logger.LogInformation("Saving value to cache with key: {Key}", key);
        await client.SetStringAsync(key, json, options, ctx);
    }
    
    public async Task RemoveAsync(string key, CancellationToken ctx)
    {
        logger.LogInformation("Removing value from cache with key: {Key}", key);
        await client.RemoveAsync(key, ctx);
    }
}
