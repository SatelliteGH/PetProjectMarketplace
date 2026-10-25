using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Categories.CreateCategory;

public sealed class CreateCategoryHandler(AppDbContext dbContext)
{
    public async Task<int> Handle(CreateCategoryRequest request,
                                  CancellationToken cancellationToken = default)
    {
        Category category = new()
        {
            Name = request.Name.Trim()
        };

        dbContext.Categories.Add(category);

        await dbContext.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}