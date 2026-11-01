using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace PetProject.API.Infrastructure.Caching;

public class CacheService(IDistributedCache cache) : ICacheService
{
    public async Task<T?> TryGetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        byte[]? cachedData = await cache.GetAsync(key, cancellationToken);

        if (cachedData is null)
        {
            return default(T?);
        }

        return JsonSerializer.Deserialize<T>(cachedData);
    }


    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        byte[] serializedData = JsonSerializer.SerializeToUtf8Bytes(value);

        DistributedCacheEntryOptions options = new()
        {
            AbsoluteExpirationRelativeToNow = expiration
        };

        await cache.SetAsync(key, serializedData, options, cancellationToken);
    }


    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        return cache.RemoveAsync(key, cancellationToken);
    }
}