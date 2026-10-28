using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.PublishProduct;

public class PublishProductHandler(AppDbContext dbContext)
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
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}