using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public static class GetSellerOrderItemsEndpoint
{
    public static void MapGetSellerOrderItemsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/seller/order-items", GetSellerOrderItems)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(GetSellerOrderItems).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetSellerOrderItems([AsParameters] GetSellerOrderItemsRequest request,
                                                           ClaimsPrincipal user,
                                                           IValidator<GetSellerOrderItemsRequest> validator,
                                                           GetSellerOrderItemsHandler handler,
                                                           CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        CursorPage<SellerOrderItemResponse> page = await handler.Handle(userId, request, cancellationToken);

        return Results.Ok(page);
    }
}
