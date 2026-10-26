namespace PetProject.API.Features.Products.GetProducts;

public static class GetProductsEndpoint
{
    public static void MapGetProductsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/products", GetProducts);
    }


    private static async Task<IResult> GetProducts([AsParameters] GetProductsRequest request,
                                                   GetProductsHandler handler,
                                                   CancellationToken cancellationToken)
    {
        IReadOnlyList<ProductResponse> products = await handler.Handle(request, cancellationToken);

        return Results.Ok(products);
    }
}