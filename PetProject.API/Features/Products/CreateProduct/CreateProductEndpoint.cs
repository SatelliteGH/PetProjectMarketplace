using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Authorization;

namespace PetProject.API.Features.Products.CreateProduct;

public static class CreateProductEndpoint
{
    public static void MapCreateProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/products", CreateProduct)
           .RequireAuthorization(PermissionCodes.ProductsCreate);
    }


    private static async Task<IResult> CreateProduct([FromBody] CreateProductRequest request,
                                                     ClaimsPrincipal user,
                                                     IValidator<CreateProductRequest> validator,
                                                     CreateProductHandler handler,
                                                     CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        try
        {
            int productId = await handler.Handle(request, userId, cancellationToken);

            return Results.Created($"/api/products/{productId}", new { id = productId });
        }
        catch (SellerProfileNotFoundException)
        {
            return Results.Forbid();
        }
    }
}