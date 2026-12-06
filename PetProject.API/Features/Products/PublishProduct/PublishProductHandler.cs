using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.PublishProduct;

public partial class PublishProductHandler(AppDbContext dbContext,
                                           TimeProvider timeProvider,
                                           ILogger<PublishProductHandler> logger)
{
    public async Task Handle(int productId, int userIdValue, CancellationToken cancellationToken)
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

        if (result.OwnerUserId != userIdValue)
            throw new ProductOwnershipException();

        result.Product.IsPublished = true;
        result.Product.PublishedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);

        LogProductPublishedSuccessfully(result.Product.Id);
    }


    [LoggerMessage(LogLevel.Information, "Product {ProductId} was successfully published.")]
    partial void LogProductPublishedSuccessfully(int productId);
}