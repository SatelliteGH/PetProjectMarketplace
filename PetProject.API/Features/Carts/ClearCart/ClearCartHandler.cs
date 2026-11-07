using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.ClearCart;

public sealed partial class ClearCartHandler(AppDbContext dbContext,
                                             ILogger<ClearCartHandler> logger)
{
    public async Task Handle(int buyerId, int cartId, CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(CartMetrics.Clear.ActivityName);
        activity?.SetTag("user.id", buyerId);
        activity?.SetTag("cart.id", cartId);

        try
        {
            int? cartOwnerId = await dbContext.Carts
                                              .Where(cart => cart.Id == cartId)
                                              .Select(cart => (int?)cart.BuyerId)
                                              .SingleOrDefaultAsync(cancellationToken);

            if (cartOwnerId is null)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.CartNotFound);
                LogCartNotFound(cartId, buyerId);
                throw new CartNotFoundException();
            }

            if (cartOwnerId.Value != buyerId)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.Forbidden);
                LogCartAccessDenied(cartId, buyerId);
                throw new CartNotFoundException();
            }

            List<CartItemStatistics> items = await dbContext.CartItems
                                                            .Where(item => item.CartId == cartId)
                                                            .Select(item => new CartItemStatistics(item.Quantity, item.Product.Price))
                                                            .ToListAsync(cancellationToken);

            long itemsCount = items.Count;
            decimal totalValue = items.Sum(item => item.Quantity * item.Price);

            await dbContext.CartItems
                           .Where(item => item.CartId == cartId)
                           .ExecuteDeleteAsync(cancellationToken);

            CartMetrics.ItemsCleared.Add(itemsCount);
            CartMetrics.RecordCartStats(itemsCount, totalValue);

            activity?.AddEvent(new ActivityEvent("CartCleared", tags: new ActivityTagsCollection
            {
                { "cart.id", cartId },
                { "items.cleared", itemsCount },
                { "cart.total_value", (double)totalValue }
            }));
            activity?.SetStatus(ActivityStatusCode.Ok);

            LogCartCleared(cartId, itemsCount, totalValue, buyerId);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    [LoggerMessage(LogLevel.Warning, "Cart {CartId} was not found for user {UserId}.")]
    partial void LogCartNotFound(int cartId, int userId);


    [LoggerMessage(LogLevel.Warning, "User {UserId} attempted to clear cart {CartId} owned by another buyer.")]
    partial void LogCartAccessDenied(int cartId, int userId);


    [LoggerMessage(LogLevel.Information, "Cart {CartId} was cleared for user {UserId}. Items removed: {ItemsCount}, total value: {TotalValue}.")]
    partial void LogCartCleared(int cartId, long itemsCount, decimal totalValue, int userId);


    private sealed record CartItemStatistics(int Quantity, decimal Price);
}
