using System.Diagnostics;
using PetProject.API.Domain.Carts;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.CreateCart;

public sealed partial class CreateCartHandler(ILogger<CreateCartHandler> logger,
                                              CartService cartService)
{
    public async Task<int> Handle(CreateCartRequest request, int userId, CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(CartMetrics.Create.ActivityName);
        TelemetryCallbackHandlerStarted(request, userId, activity);

        Cart cart = await cartService.CreateCart(userId,
                                                 request.Name.Trim(),
                                                 request.IsDefault,
                                                 cancellationToken);

        TelemetryCallbackCartCreated(activity, cart);
        LogCartWasCreatedForUserSuccessfully(cart.Id, userId);
        return cart.Id;
    }


    private static void TelemetryCallbackHandlerStarted(CreateCartRequest request, int userId, Activity? activity)
    {
        activity?.SetTag("user.id", userId);
        activity?.SetTag("cart.name", request.Name);
        activity?.SetTag("cart.is_default", request.IsDefault);
    }


    private static void TelemetryCallbackCartCreated(Activity? activity, Cart cart)
    {
        activity?.AddEvent(new ActivityEvent("CartCreated", tags: new ActivityTagsCollection
        {
            { "cart.id", cart.Id },
            { "cart.is_default", cart.IsDefault }
        }));
        CartMetrics.Create.Created.Add(1);
    }


    [LoggerMessage(LogLevel.Information, "Cart {CartId} was successfully created for user {UserId}.")]
    partial void LogCartWasCreatedForUserSuccessfully(int cartId, int userId);
}
