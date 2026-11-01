namespace PetProject.API.Features.Categories.Caching;

public static class CategoriesCache
{
    public const string CacheKey = "categories:all";
    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
}