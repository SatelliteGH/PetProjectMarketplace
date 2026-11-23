using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Features.Orders.GetOrders;

namespace PetProject.API.Features.Orders.GetOrder;

public static class GetOrderEndpoint
{
    public static void MapGetOrderEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orders/{id:int}", GetOrder)
           .WithTags(ApiRouteTags.Orders)
           .WithSummary(nameof(GetOrder).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetOrder(int id,
                                                ClaimsPrincipal user,
                                                GetOrderHandler handler,
                                                CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        OrderResponse order = await handler.Handle(id, userId, cancellationToken);

        return Results.Ok(order);
    }
}
