using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.UpdateProduct;
using PetProject.API.Infrastructure.Persistence;

public sealed partial class UpdateProductHandler(AppDbContext dbContext, ILogger<UpdateProductHandler> logger)
{
    public async Task Handle(int productId,
                             int userId,
                             UpdateProductRequest request,
                             CancellationToken cancellationToken = default)
    {
        var result = await dbContext.Products
                                    .Where(product => product.Id == productId)
                                    .Select(product => new
                                     {
                                         Product = product,
                                         OwnerUserId = product.SellerProfile.UserId
                                     })
                                    .SingleOrDefaultAsync(cancellationToken);

        if (result is null)
            throw new ProductNotFoundException();

        if (result.OwnerUserId != userId)
            throw new ProductOwnershipException();


        Product product = result.Product;
        if (request.Name is not null)
            product.Name = request.Name;

        if (request.Description is not null)
            product.Description = request.Description;

        if (request.Price.HasValue)
            product.Price = request.Price.Value;

        if (request.CategoryId.HasValue)
        {
            bool categoryExists = await dbContext.Categories.AnyAsync(category => category.Id == request.CategoryId.Value,
                                                                      cancellationToken);

            if (!categoryExists)
                throw new CategoryNotFoundException(request.CategoryId.Value);

            product.CategoryId = request.CategoryId.Value;
        }


        await dbContext.SaveChangesAsync(cancellationToken);

        LogProductUpdatedSuccessfully(userId, productId);
    }


    [LoggerMessage(LogLevel.Information, "User '{UserId}' successfully updated product '{ProductId}'.")]
    partial void LogProductUpdatedSuccessfully(int userId, int productId);
}