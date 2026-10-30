using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.CreateProduct;

public sealed partial class CreateProductHandler(AppDbContext dbContext, ILogger<CreateProductHandler> logger)
{
    public async Task<int> Handle(CreateProductRequest request,
                                  int userId,
                                  CancellationToken cancellationToken = default)
    {
        int? sellerProfileId = await dbContext.SellerProfiles
                                              .Where(profile => profile.UserId == userId)
                                              .Select(profile => (int?)profile.UserId)
                                              .SingleOrDefaultAsync(cancellationToken);

        if (sellerProfileId is null)
            throw new SellerProfileNotFoundException();

        bool categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
            throw new CategoryNotFoundException(request.CategoryId);

        Product product = new()
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            CategoryId = request.CategoryId,
            SellerProfileId = sellerProfileId.Value,
            IsPublished = false
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        LogProductCreatedSuccessfully(product.Id);
        return product.Id;
    }


    [LoggerMessage(LogLevel.Information, "Product {ProductId} was successfully created.")]
    partial void LogProductCreatedSuccessfully(int productId);
}