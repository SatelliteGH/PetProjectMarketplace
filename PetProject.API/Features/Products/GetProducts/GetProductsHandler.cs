using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Products.GetProducts;

public sealed class GetProductsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ProductResponse>> Handle(CancellationToken cancellationToken = default)
    {
        return await dbContext.Products
                              .AsNoTracking()
                              .Where(product => product.IsPublished)
                              .Select(product => new ProductResponse(product.Id,
                                                                     product.Name,
                                                                     product.Description,
                                                                     product.Price,
                                                                     product.CategoryId,
                                                                     product.Category.Name,
                                                                     product.SellerProfile.StoreName))
                              .ToListAsync(cancellationToken);
    }
}