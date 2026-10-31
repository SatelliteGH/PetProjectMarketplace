using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

public sealed class GetProductsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ProductResponse>> Handle(GetProductsRequest request,
                                                             CancellationToken cancellationToken = default)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(nameof(GetProductsHandler));

        activity?.AddTag("products.category_id", request.CategoryId);
        activity?.AddTag("products.min_price", request.MinPrice);
        activity?.AddTag("products.max_price", request.MaxPrice);
        activity?.AddTag("products.seller_profile_id", request.SellerProfileId);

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