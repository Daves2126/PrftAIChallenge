using Microsoft.Extensions.Configuration;

namespace PrftAIChallenge.Infrastructure.Configuration;

using Microsoft.Extensions.DependencyInjection;
using Cache;

public static class ServicesSetup
{
    public static async Task<IServiceCollection> AddInfrastructureAsync(this IServiceCollection services, IConfiguration configuration)
    {
        await services.AddAiSetupAsync(configuration);
        services.AddDistributedMemoryCache();
        services.AddSingleton<ICacheStore, CacheStore>();
        return services;
    }
}
