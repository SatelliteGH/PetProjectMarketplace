using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Carts.Observability;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Carts.AddItemToCart;

public sealed partial class AddItemToCartHandler(AppDbContext dbContext,
                                                 CartService cartService,
                                                 ILogger<AddItemToCartHandler> logger)
{
    public async Task Handle(int buyerId, AddItemToCartRequest request, CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(CartMetrics.AddItem.ActivityName);
        activity?.SetTag("user.id", buyerId);
        activity?.SetTag("product.id", request.ProductId);
        activity?.SetTag("quantity.requested", request.Quantity);

        try
        {
            Product? product = await dbContext.Products
                                              .AsNoTracking()
                                              .SingleOrDefaultAsync(p => p.Id == request.ProductId && p.IsPublished && !p.IsDeleted,
                                                                    cancellationToken);

            if (product is null)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.ProductNotFound);
                LogProductNotFoundForAdding(request.ProductId);
                throw new ProductNotFoundException();
            }

            await using IDbContextTransaction transaction = await dbContext.Database
                                                                           .BeginTransactionAsync(cancellationToken);

            int cartId = await ResolveCartId(buyerId, request.CartId, transaction, cancellationToken);
            activity?.SetTag("cart.id", cartId);

            CartItem? cartItem = await dbContext.CartItems
                                                .SingleOrDefaultAsync(item => item.CartId == cartId && item.ProductId == product.Id,
                                                                      cancellationToken);

            int existingQuantity = cartItem?.Quantity ?? 0;

            if (product.Stock < request.Quantity + existingQuantity)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.InsufficientStock);
                LogInsufficientStock(product.Id, request.Quantity, existingQuantity, product.Stock);
                throw new ProductInsufficientStockException(product.Stock, request.Quantity);
            }

            if (cartItem is not null)
            {
                cartItem.Quantity += request.Quantity;
            }
            else
            {
                cartItem = new CartItem
                {
                    CartId = cartId,
                    ProductId = product.Id,
                    Quantity = request.Quantity
                };

                await dbContext.CartItems.AddAsync(cartItem, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            CartStatistics statistics = await GetCartStatistics(cartId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            int totalQuantity = existingQuantity + request.Quantity;

            CartMetrics.ItemsAdded.Add(request.Quantity);
            CartMetrics.RecordCartStats(statistics.ItemsCount, statistics.TotalValue);

            activity?.AddEvent(new ActivityEvent("ItemAdded", tags: new ActivityTagsCollection
            {
                { "cart.id", cartId },
                { "product.id", product.Id },
                { "quantity.added", request.Quantity },
                { "quantity.total", totalQuantity }
            }));
            activity?.SetStatus(ActivityStatusCode.Ok);

            LogItemAddedToCart(cartId, product.Id, request.Quantity, totalQuantity, buyerId);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    private async Task<int> ResolveCartId(int buyerId,
                                          int? requestedCartId,
                                          IDbContextTransaction transaction,
                                          CancellationToken cancellationToken)
    {
        if (requestedCartId.HasValue)
        {
            int? cartOwnerId = await dbContext.Carts
                                              .Where(cart => cart.Id == requestedCartId.Value)
                                              .Select(cart => (int?)cart.BuyerId)
                                              .SingleOrDefaultAsync(cancellationToken);

            if (cartOwnerId is null)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.CartNotFound);
                LogCartNotFound(requestedCartId.Value, buyerId);
                throw new CartNotFoundException();
            }

            if (cartOwnerId.Value != buyerId)
            {
                CartMetrics.RecordOperationFailed(CartMetrics.FailureReasons.Forbidden);
                LogCartAccessDenied(requestedCartId.Value, buyerId);
                throw new CartNotFoundException();
            }

            return requestedCartId.Value;
        }

        Cart? defaultCart = await dbContext.Carts
                                           .SingleOrDefaultAsync(cart => cart.BuyerId == buyerId && cart.IsDefault,
                                                                 cancellationToken);

        if (defaultCart is not null)
            return defaultCart.Id;

        Cart cart = await cartService.CreateCart(buyerId, "Default", true, cancellationToken, transaction);
        return cart.Id;
    }


    private async Task<CartStatistics> GetCartStatistics(int cartId, CancellationToken cancellationToken)
    {
        List<CartItemStatistics> items = await dbContext.CartItems
                                                        .AsNoTracking()
                                                        .Where(item => item.CartId == cartId)
                                                        .Select(item => new CartItemStatistics(item.Quantity, item.Product.Price))
                                                        .ToListAsync(cancellationToken);

        return new CartStatistics(items.Count, items.Sum(item => item.Quantity * item.Price));
    }


    [LoggerMessage(LogLevel.Warning, "Product {ProductId} was not found or is not available for adding to the cart.")]
    partial void LogProductNotFoundForAdding(int productId);


    [LoggerMessage(LogLevel.Warning, "Not enough stock for product {ProductId}. Requested: {Requested}, already in cart: {ExistingQuantity}, available: {Available}.")]
    partial void LogInsufficientStock(int productId, int requested, int existingQuantity, int available);


    [LoggerMessage(LogLevel.Warning, "Cart {CartId} was not found for user {UserId}.")]
    partial void LogCartNotFound(int cartId, int userId);


    [LoggerMessage(LogLevel.Warning, "User {UserId} attempted to add an item to cart {CartId} owned by another buyer.")]
    partial void LogCartAccessDenied(int cartId, int userId);


    [LoggerMessage(LogLevel.Information, "Product {ProductId} x{QuantityAdded} was added to cart {CartId} for user {UserId}. Total quantity: {TotalQuantity}.")]
    partial void LogItemAddedToCart(int cartId, int productId, int quantityAdded, int totalQuantity, int userId);


    private sealed record CartItemStatistics(int Quantity, decimal Price);


    private sealed record CartStatistics(long ItemsCount, decimal TotalValue);
}