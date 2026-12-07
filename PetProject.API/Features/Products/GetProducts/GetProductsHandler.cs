using System.Diagnostics;
using PetProject.API.Common.Pagination;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Observability;

public sealed class GetProductsHandler(ProductCatalogQuery catalogQuery)
{
    public async Task<CursorPage<ProductResponse>> Handle(GetProductsRequest request,
                                                          CancellationToken cancellationToken = default)
    {
        using Activity? activity = StartActivity(request);


        IQueryable<ProductResponse> responses = catalogQuery.Build(request)
                                                            .Select(product => new ProductResponse(product.Id,
                                                                                                   product.Name,
                                                                                                   product.Description,
                                                                                                   product.Price,
                                                                                                   product.PublishedAt,
                                                                                                   product.CategoryId,
                                                                                                   product.Category.Name,
                                                                                                   product.SellerProfile.StoreName));

        return await responses.ToCursorPageAsync(request.Limit,
                                                 response => ProductCatalogCursor.Create(response,
                                                                                         request.SortBy,
                                                                                         request.SortDirection),
                                                 cancellationToken);
    }


    private static Activity? StartActivity(GetProductsRequest request)
    {
        Activity? activity = Telemetry.ActivitySource.StartActivity(nameof(GetProductsHandler));

        activity?.AddTag("products.category_id", request.CategoryId);
        activity?.AddTag("products.min_price", request.MinPrice);
        activity?.AddTag("products.max_price", request.MaxPrice);
        activity?.AddTag("products.seller_profile_id", request.SellerProfileId);
        activity?.AddTag("products.sort_by", request.SortBy);
        activity?.AddTag("products.sort_direction", request.SortDirection);

        return activity;
    }
}