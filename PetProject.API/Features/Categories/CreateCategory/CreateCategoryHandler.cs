using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Categories.CreateCategory;

public sealed partial class CreateCategoryHandler(AppDbContext dbContext, ILogger<CreateCategoryHandler> logger)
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

        LogCategoryCreatedSuccessfully(category.Id);
        return category.Id;
    }


    [LoggerMessage(LogLevel.Information, "Category {CategoryId} was successfully created.")]
    partial void LogCategoryCreatedSuccessfully(int categoryId);
}