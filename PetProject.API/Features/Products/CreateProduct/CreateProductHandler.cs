using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.CreateProduct;

public sealed class CreateProductHandler(AppDbContext dbContext)
{
    public async Task<int> Handle(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        bool categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == request.CategoryId,
                                                                  cancellationToken);

        if (!categoryExists)
        {
            throw new InvalidOperationException($"Category with ID {request.CategoryId} was not found.");
        }

        Product product = new()
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            CategoryId = request.CategoryId,
            SellerProfileId = request.SellerProfileId,
            IsPublished = false
        };

        dbContext.Products.Add(product);

        await dbContext.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}