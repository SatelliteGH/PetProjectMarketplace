namespace PetProject.API.Features.Products.GetProducts;

public static class GetProductsEndpoint
{
    public static void MapGetProductsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/products", GetProducts);
    }

    private static async Task<IResult> GetProducts(GetProductsHandler handler,
                                                   CancellationToken cancellationToken)
    {
        IReadOnlyList<ProductResponse> products = await handler.Handle(cancellationToken);

        return Results.Ok(products);
    }
}