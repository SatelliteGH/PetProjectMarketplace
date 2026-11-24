using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.CreateOrder;

public static class CreateOrderEndpoint
{
    private const int MaxIdempotencyKeyLength = 128;


    public static void MapCreateOrderEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", CreateOrder)
           .RequireAuthorization()
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(CreateOrder).ToDisplayName());
    }


    private static async Task<IResult> CreateOrder([FromBody] CreateOrderRequest request,
                                                   [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
                                                   ClaimsPrincipal user,
                                                   IValidator<CreateOrderRequest> validator,
                                                   CreateOrderHandler handler,
                                                   HttpContext context,
                                                   CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if(!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        if (idempotencyKey is { Length: > MaxIdempotencyKeyLength })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Idempotency-Key"] = [$"Idempotency-Key must be at most {MaxIdempotencyKeyLength} characters."]
            });
        }

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        string? key = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey;

        CreateOrderResult result = await handler.Handle(userId, request, key, cancellationToken);

        return result.IsNew
                   ? Results.Created($"/api/orders/{result.OrderId}", new { id = result.OrderId })
                   : Results.Ok(new { id = result.OrderId });
    }
}
