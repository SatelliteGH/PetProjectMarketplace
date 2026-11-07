using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Carts.CreateCart;

public static class CreateCartEndpoint
{
    public static void MapCreateCartEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/carts", CreateCart)
           .WithTags(ApiRouteTags.Carts)
           .WithSummary(nameof(CreateCart).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> CreateCart([FromBody] CreateCartRequest request,
                                                  ClaimsPrincipal user,
                                                  IValidator<CreateCartRequest> validator,
                                                  CreateCartHandler handler,
                                                  CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        try
        {
            int cartId = await handler.Handle(request, userId, cancellationToken);

            return Results.Created($"/api/carts/{cartId}", new { id = cartId });
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new DefaultCartAlreadyExistsException(userId);
        }
    }
}