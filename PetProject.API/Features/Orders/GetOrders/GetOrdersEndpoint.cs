using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Orders.GetOrders;

public static class GetOrdersEndpoint
{
    public static void MapGetOrdersEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orders", GetOrders)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(GetOrders).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetOrders(ClaimsPrincipal user,
                                                 GetOrdersHandler handler,
                                                 CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        IReadOnlyList<OrderResponse> orders = await handler.Handle(userId, cancellationToken);

        return Results.Ok(orders);
    }
}
