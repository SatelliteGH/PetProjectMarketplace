using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Categories.GetCategories;

public sealed class GetCategoriesHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<CategoryResponse>> Handle(CancellationToken cancellationToken = default)
    {
        return await dbContext.Categories
                              .AsNoTracking()
                              .Select(category => new CategoryResponse(category.Id, category.Name))
                              .ToListAsync(cancellationToken);
    }
}