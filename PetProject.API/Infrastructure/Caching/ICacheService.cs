namespace PetProject.API.Infrastructure.Caching;

public interface ICacheService
{
    Task<T?> TryGetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}