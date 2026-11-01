using Microsoft.EntityFrameworkCore;
using PetProject.API.Features.Categories.Caching;
using PetProject.API.Infrastructure.Caching;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Categories.GetCategories;

public sealed class GetCategoriesHandler(AppDbContext dbContext, ICacheService cache)
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CategoryResponse>? cachedCategories =
            await cache.TryGetAsync<IReadOnlyList<CategoryResponse>>(CategoriesCache.CacheKey, cancellationToken);

        if (cachedCategories is not null)
        {
            return cachedCategories;
        }

        List<CategoryResponse> categories = await dbContext.Categories
                                                           .AsNoTracking()
                                                           .Select(category => new CategoryResponse(category.Id, category.Name))
                                                           .ToListAsync(cancellationToken);

        await cache.SetAsync(CategoriesCache.CacheKey, categories, CategoriesCache.CacheDuration, cancellationToken);
        return categories;
    }
}