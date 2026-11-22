using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.CreateOrder;

public static class CreateOrderEndpoint
{
    public static void MapCreateOrderEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", CreateOrder)
           .RequireAuthorization()
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(CreateOrder).ToDisplayName());
    }


    private static async Task<IResult> CreateOrder([FromBody] CreateOrderRequest request,
                                                   ClaimsPrincipal user,
                                                   IValidator<CreateOrderRequest> validator,
                                                   CreateOrderHandler handler,
                                                   HttpContext context,
                                                   CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if(!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        int orderId = await handler.Handle(userId, request, cancellationToken);

        return Results.Created($"/api/orders/{orderId}", new { id = orderId });
    }
}