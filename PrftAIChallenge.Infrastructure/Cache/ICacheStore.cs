namespace PrftAIChallenge.Infrastructure.Cache;

public interface ICacheStore
{
    Task<T?> GetAsync<T>(string key, CancellationToken ctx);
    Task SetAsync<T>(string key, T value, CancellationToken ctx, TimeSpan? expiration = null);
    Task RemoveAsync(string key, CancellationToken ctx);
}