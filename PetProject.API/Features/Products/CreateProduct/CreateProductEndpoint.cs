using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

namespace PetProject.API.Features.Products.CreateProduct;

public static class CreateProductEndpoint
{
    public static void MapCreateProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/products", CreateProduct)
           .RequireAuthorization();
    }


    private static async Task<IResult> CreateProduct([FromBody] CreateProductRequest request,
                                                     IValidator<CreateProductRequest> validator,
                                                     CreateProductHandler handler,
                                                     CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        int productId = await handler.Handle(request, cancellationToken);

        return Results.Created($"/api/products/{productId}", new { id = productId });
    }
}