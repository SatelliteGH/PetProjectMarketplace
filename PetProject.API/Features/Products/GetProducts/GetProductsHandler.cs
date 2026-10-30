using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;

public sealed class GetProductsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ProductResponse>> Handle(GetProductsRequest request,
                                                             CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Products
                                             .AsNoTracking()
                                             .Where(product => product.IsPublished);

        if (request.CategoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == request.CategoryId.Value);
        }

        if (request.MinPrice.HasValue)
        {
            query = query.Where(product => product.Price >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            query = query.Where(product => product.Price <= request.MaxPrice.Value);
        }

        if (request.SellerProfileId.HasValue)
        {
            query = query.Where(product => product.SellerProfileId == request.SellerProfileId.Value);
        }

        return await query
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