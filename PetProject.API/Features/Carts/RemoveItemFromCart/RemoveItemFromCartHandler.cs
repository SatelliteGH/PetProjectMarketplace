using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.RemoveItemFromCart;

public sealed partial class RemoveItemFromCartHandler(AppDbContext dbContext,
                                                      ILogger<RemoveItemFromCartHandler> logger)
{
    public async Task Handle(int buyerId, int cartId, int productId, CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(CartMetrics.RemoveItem.ActivityName);
        activity?.SetTag("user.id", buyerId);
        activity?.SetTag("cart.id", cartId);
        activity?.SetTag("product.id", productId);

        try
        {
            CartItem? cartItem = await dbContext.CartItems
                                                .Include(item => item.Cart)
                                                .SingleOrDefaultAsync(item => item.CartId == cartId && item.ProductId == productId,
                                                                      cancellationToken);

            if (cartItem is null)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.CartItemNotFound);
                LogCartItemNotFound(cartId, productId, buyerId);
                throw new CartItemNotFoundException();
            }

            if (cartItem.Cart.BuyerId != buyerId)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.Forbidden);
                LogCartItemAccessDenied(cartId, productId, buyerId);
                throw new CartItemNotFoundException();
            }

            int removedQuantity = cartItem.Quantity;

            dbContext.CartItems.Remove(cartItem);
            await dbContext.SaveChangesAsync(cancellationToken);

            CartMetrics.ItemsRemoved.Add(removedQuantity);

            activity?.AddEvent(new ActivityEvent("ItemRemoved", tags: new ActivityTagsCollection
            {
                { "cart.id", cartId },
                { "product.id", productId },
                { "quantity.removed", removedQuantity }
            }));
            activity?.SetStatus(ActivityStatusCode.Ok);

            LogItemRemovedFromCart(cartId, productId, removedQuantity, buyerId);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    [LoggerMessage(LogLevel.Warning, "Item for product {ProductId} was not found in cart {CartId} for user {UserId}.")]
    partial void LogCartItemNotFound(int cartId, int productId, int userId);


    [LoggerMessage(LogLevel.Warning, "User {UserId} attempted to remove product {ProductId} from cart {CartId} owned by another buyer.")]
    partial void LogCartItemAccessDenied(int cartId, int productId, int userId);


    [LoggerMessage(LogLevel.Information, "Product {ProductId} x{RemovedQuantity} was removed from cart {CartId} for user {UserId}.")]
    partial void LogItemRemovedFromCart(int cartId, int productId, int removedQuantity, int userId);
}
