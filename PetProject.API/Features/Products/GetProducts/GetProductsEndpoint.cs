using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Products.GetProducts;

public static class GetProductsEndpoint
{
    public static void MapGetProductsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/products", GetProducts)
           .WithTags(ApiRouteTags.Products)
           .WithSummary(nameof(GetProducts).ToDisplayName());
    }


    private static async Task<IResult> GetProducts([AsParameters] GetProductsRequest request,
                                                   IValidator<GetProductsRequest> validator,
                                                   GetProductsHandler handler,
                                                   CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        IReadOnlyList<ProductResponse> products = await handler.Handle(request, cancellationToken);

        return Results.Ok(products);
    }
}