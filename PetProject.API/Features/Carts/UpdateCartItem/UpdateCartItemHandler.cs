using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.UpdateCartItem;

public sealed partial class UpdateCartItemHandler(AppDbContext dbContext,
                                                 ILogger<UpdateCartItemHandler> logger)
{
    public async Task Handle(int buyerId,
                             int cartId,
                             int productId,
                             UpdateCartItemRequest request,
                             CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(CartMetrics.UpdateItem.ActivityName);
        activity?.SetTag("user.id", buyerId);
        activity?.SetTag("cart.id", cartId);
        activity?.SetTag("product.id", productId);
        activity?.SetTag("quantity.requested", request.Quantity);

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

            activity?.SetTag("quantity.previous", cartItem.Quantity);

            Product? product = await dbContext.Products
                                              .AsNoTracking()
                                              .SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);

            if (product is null)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.ProductNotFound);
                LogProductNotFound(productId);
                throw new ProductNotFoundException();
            }

            if (product.Stock < request.Quantity)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.InsufficientStock);
                LogInsufficientStock(productId, request.Quantity, product.Stock);
                throw new ProductInsufficientStockException(product.Stock, request.Quantity);
            }

            int targetCartId = request.CartId ?? cartId;
            int previousQuantity = cartItem.Quantity;
            bool moved = targetCartId != cartId;

            if (moved)
            {
                activity?.SetTag("cart.target_id", targetCartId);

                bool targetCartExists = await dbContext.Carts
                                                       .AnyAsync(cart => cart.Id == targetCartId && cart.BuyerId == buyerId,
                                                                 cancellationToken);

                if (!targetCartExists)
                {
                    CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.CartNotFound);
                    LogTargetCartNotFound(targetCartId, buyerId);
                    throw new CartNotFoundException();
                }

                bool itemAlreadyInTargetCart = await dbContext.CartItems
                                                              .AnyAsync(item => item.CartId == targetCartId && item.ProductId == productId,
                                                                        cancellationToken);

                if (itemAlreadyInTargetCart)
                {
                    CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.CartItemAlreadyExists);
                    LogCartItemAlreadyExists(targetCartId, productId, buyerId);
                    throw new CartItemAlreadyExistsException();
                }

                // (CartId, ProductId) is the primary key, so the key cannot be changed in place.
                dbContext.CartItems.Remove(cartItem);

                await dbContext.CartItems.AddAsync(new CartItem
                {
                    CartId = targetCartId,
                    ProductId = productId,
                    Quantity = request.Quantity
                }, cancellationToken);
            }
            else
            {
                cartItem.Quantity = request.Quantity;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            CartMetrics.ItemsUpdated.Add(1);

            activity?.AddEvent(new ActivityEvent(moved ? "ItemMoved" : "ItemUpdated", tags: new ActivityTagsCollection
            {
                { "cart.id", cartId },
                { "cart.target_id", targetCartId },
                { "product.id", productId },
                { "quantity.previous", previousQuantity },
                { "quantity.new", request.Quantity }
            }));
            activity?.SetStatus(ActivityStatusCode.Ok);

            if (moved)
                LogCartItemMoved(cartId, targetCartId, productId, request.Quantity, buyerId);
            else
                LogCartItemQuantityChanged(cartId, productId, previousQuantity, request.Quantity, buyerId);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    [LoggerMessage(LogLevel.Warning, "Item for product {ProductId} was not found in cart {CartId} for user {UserId}.")]
    partial void LogCartItemNotFound(int cartId, int productId, int userId);


    [LoggerMessage(LogLevel.Warning, "User {UserId} attempted to update product {ProductId} in cart {CartId} owned by another buyer.")]
    partial void LogCartItemAccessDenied(int cartId, int productId, int userId);


    [LoggerMessage(LogLevel.Warning, "Product {ProductId} was not found while updating a cart item.")]
    partial void LogProductNotFound(int productId);


    [LoggerMessage(LogLevel.Warning, "Not enough stock for product {ProductId}. Requested: {Requested}, available: {Available}.")]
    partial void LogInsufficientStock(int productId, int requested, int available);


    [LoggerMessage(LogLevel.Warning, "Target cart {TargetCartId} was not found for user {UserId}.")]
    partial void LogTargetCartNotFound(int targetCartId, int userId);


    [LoggerMessage(LogLevel.Warning, "Cart {CartId} already contains product {ProductId} for user {UserId}.")]
    partial void LogCartItemAlreadyExists(int cartId, int productId, int userId);


    [LoggerMessage(LogLevel.Information, "Cart item {ProductId} quantity in cart {CartId} changed from {PreviousQuantity} to {NewQuantity} for user {UserId}.")]
    partial void LogCartItemQuantityChanged(int cartId, int productId, int previousQuantity, int newQuantity, int userId);


    [LoggerMessage(LogLevel.Information, "Product {ProductId} x{Quantity} was moved from cart {SourceCartId} to cart {TargetCartId} for user {UserId}.")]
    partial void LogCartItemMoved(int sourceCartId, int targetCartId, int productId, int quantity, int userId);
}
