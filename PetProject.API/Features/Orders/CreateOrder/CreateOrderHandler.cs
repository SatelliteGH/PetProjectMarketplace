using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Orders.CreateOrder;

public sealed partial class CreateOrderHandler(AppDbContext dbContext,
                                               TimeProvider timeProvider,
                                               IOrderRealtimeNotifier orderRealtimeNotifier,
                                               ILogger<CreateOrderHandler> logger,
                                               IOrderNotificationWriter orderNotificationWriter)
{
    public async Task<CreateOrderResult> Handle(int buyerId,
                                                CreateOrderRequest request,
                                                string? idempotencyKey,
                                                CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(OrderMetrics.Create.ActivityName);
        activity?.SetTag("user.id", buyerId);
        activity?.SetTag(OrderMetrics.Tags.PaymentWay, request.OrderPaymentWay.ToString());


        try
        {
            CreateOrderResult result = await CreateOrderCore(buyerId, request, idempotencyKey, cancellationToken);

            activity?.SetTag("order.id", result.OrderId);
            activity?.SetStatus(ActivityStatusCode.Ok);

            return result;
        }
        catch (Exception exception)
        {
            string? reason = FailureReasonFor(exception);

            if (reason is not null)
                OrderMetrics.RecordOperationFailed(reason);

            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }


    private async Task<CreateOrderResult> CreateOrderCore(int buyerId,
                                                          CreateOrderRequest request,
                                                          string? idempotencyKey,
                                                          CancellationToken cancellationToken)
    {
        if (idempotencyKey is not null)
        {
            int? existingOrderId = await FindOrderIdAsync(buyerId, idempotencyKey, cancellationToken);

            if (existingOrderId is not null)
            {
                OrderMetrics.IdempotentReplays.Add(1);
                LogIdempotentReplay(existingOrderId.Value, buyerId);

                return new CreateOrderResult(existingOrderId.Value, IsNew: false);
            }
        }

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        Cart cart = await GetCartAsync(buyerId, request.CartId, cancellationToken);
        List<CartItem> cartItems = GetRequestedItems(cart, request.ProductsInCartToAdd);

        await ReserveStockAsync(cartItems, cancellationToken);

        Order order = CreateOrder(buyerId, request, cartItems, idempotencyKey);

        await dbContext.Orders.AddAsync(order, cancellationToken);
        dbContext.CartItems.RemoveRange(cartItems);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach ((int sellerId, int[] orderItemIds) in GroupOrderItemIdsBySeller(order, cartItems))
            {
                foreach (int orderItemId in orderItemIds)
                {
                    await orderNotificationWriter.AddIfMissingAsync(sellerId,
                                                                    OrderNotificationType.OrderItemsCreated,
                                                                    order.Id,
                                                                    orderItemId,
                                                                    cancellationToken);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            LogCartModifiedConcurrently(buyerId, request.CartId);
            throw new CartModifiedConcurrentlyException();
        }
        catch (DbUpdateException exception) when (idempotencyKey is not null)
        {
            if (exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "IX_Orders_BuyerId_IdempotencyKey"
                })
            {
                await transaction.RollbackAsync(CancellationToken.None);
                dbContext.ChangeTracker.Clear();
                int? orderId = await FindOrderIdAsync(buyerId, idempotencyKey, CancellationToken.None);

                if (orderId.HasValue)
                {
                    OrderMetrics.RacesRecovered.Add(1);
                    LogConcurrentCreationRecovered(orderId.Value, buyerId);

                    return new CreateOrderResult(orderId.Value, IsNew: false);
                }
            }

            throw;
        }

        await NotifySellersSafelyAsync(order, cartItems);

        decimal totalValue = order.Items.Sum(cartItem => cartItem.UnitPrice * cartItem.Quantity);

        OrderMetrics.Create.Created.Add(1, new KeyValuePair<string, object?>(OrderMetrics.Tags.PaymentWay,
                                                                             request.OrderPaymentWay.ToString()));
        OrderMetrics.RecordOrderStats(order.Items.Count, totalValue);
        LogOrderCreated(order.Id, buyerId, order.Items.Count, totalValue, request.OrderPaymentWay);

        return new CreateOrderResult(order.Id, IsNew: true);
    }


    private static string? FailureReasonFor(Exception exception) => exception switch
    {
        CartNotFoundException => OrderMetrics.FailureReasons.CartNotFound,
        CartItemNotFoundException => OrderMetrics.FailureReasons.CartItemNotFound,
        ProductNotFoundException => OrderMetrics.FailureReasons.ProductNotFound,
        ProductInsufficientStockException => OrderMetrics.FailureReasons.InsufficientStock,
        CartModifiedConcurrentlyException => OrderMetrics.FailureReasons.CartModifiedConcurrently,
        _ => null,
    };


    private Task<int?> FindOrderIdAsync(int buyerId, string idempotencyKey, CancellationToken cancellationToken)
    {
        return dbContext.Orders
                        .AsNoTracking()
                        .Where(o => o.BuyerId == buyerId && o.IdempotencyKey == idempotencyKey)
                        .Select(o => (int?)o.Id)
                        .SingleOrDefaultAsync(cancellationToken);
    }


    private async Task NotifySellersSafelyAsync(Order order, IReadOnlyCollection<CartItem> cartItems)
    {
        IReadOnlyDictionary<int, int[]> orderItemIdsBySeller = GroupOrderItemIdsBySeller(order, cartItems);

        try
        {
            await orderRealtimeNotifier.NotifySellersAsync(order.Id, orderItemIdsBySeller, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogSellerNotificationFailed(exception, order.Id);
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.NotificationFailed);
        }
    }


    private static IReadOnlyDictionary<int, int[]> GroupOrderItemIdsBySeller(Order order,
                                                                             IReadOnlyCollection<CartItem> cartItems)
    {
        Dictionary<int, int> sellerByProductId = cartItems.ToDictionary(cartItem => cartItem.ProductId,
                                                                        cartItem => cartItem.Product.SellerProfileId);

        return order.Items
                    .GroupBy(orderItem => sellerByProductId[orderItem.ProductId!.Value])
                    .ToDictionary(group => group.Key,
                                  group => group.Select(orderItem => orderItem.Id).ToArray());
    }


    [LoggerMessage(LogLevel.Information,
                   "Order {OrderId} created by buyer {BuyerId}: {ItemsCount} item(s), total {TotalValue}, payment {PaymentWay}.")]
    partial void LogOrderCreated(int orderId, int buyerId, int itemsCount, decimal totalValue, OrderPaymentWay paymentWay);


    [LoggerMessage(LogLevel.Information, "Idempotent replay: order {OrderId} already exists for buyer {BuyerId}.")]
    partial void LogIdempotentReplay(int orderId, int buyerId);


    [LoggerMessage(LogLevel.Information,
                   "Concurrent order creation recovered: returning existing order {OrderId} for buyer {BuyerId}.")]
    partial void LogConcurrentCreationRecovered(int orderId, int buyerId);


    [LoggerMessage(LogLevel.Warning,
                   "Cart {CartId} of buyer {BuyerId} was modified concurrently, order creation aborted.")]
    partial void LogCartModifiedConcurrently(int buyerId, int cartId);


    [LoggerMessage(LogLevel.Warning, "Failed to notify sellers about order {OrderId}.")]
    partial void LogSellerNotificationFailed(Exception exception, int orderId);


    private async Task<Cart> GetCartAsync(int buyerId, int cartId, CancellationToken cancellationToken)
    {
        Cart? cart = await dbContext.Carts
                                    .Include(cart => cart.Items)
                                    .ThenInclude(cartItem => cartItem.Product)
                                    .SingleOrDefaultAsync(cart => cart.Id == cartId && cart.BuyerId == buyerId,
                                                          cancellationToken);

        return cart ?? throw new CartNotFoundException();
    }


    private static List<CartItem> GetRequestedItems(Cart cart, IReadOnlyCollection<int> requestedProductIds)
    {
        List<CartItem> cartItems = cart.Items
                                       .Where(cartItem => requestedProductIds.Contains(cartItem.ProductId))
                                       .ToList();

        if (cartItems.Count != requestedProductIds.Distinct().Count())
            throw new CartItemNotFoundException();

        if (cartItems.Any(cartItem => !cartItem.Product.IsVisible))
            throw new ProductNotFoundException();

        return cartItems;
    }


    private async Task ReserveStockAsync(List<CartItem> cartItems, CancellationToken cancellationToken)
    {
        foreach (CartItem cartItem in cartItems)
        {
            int affectedRows = await dbContext.Products
                                              .Where(product => product.Id == cartItem.ProductId &&
                                                                product.Stock >= cartItem.Quantity)
                                              .ExecuteUpdateAsync(setters => setters.SetProperty(product => product.Stock,
                                                                                                 product => product.Stock - cartItem.Quantity),
                                                                  cancellationToken);

            if (affectedRows == 0)
                throw new ProductInsufficientStockException(cartItem.Product.Stock, cartItem.Quantity);
        }
    }


    private Order CreateOrder(int buyerId, CreateOrderRequest request, IEnumerable<CartItem> cartItems, string? idempotencyKey)
    {
        Order order = new()
        {
            BuyerId = buyerId,
            DeliveryAddress = request.DeliveryAddress,
            PaymentWay = request.OrderPaymentWay,
            IdempotencyKey = idempotencyKey,
            OrderDate = timeProvider.GetUtcNow()
        };

        foreach (CartItem cartItem in cartItems)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = cartItem.ProductId,
                ProductName = cartItem.Product.Name,
                Quantity = cartItem.Quantity,
                Status = OrderStatus.Pending,
                UnitPrice = cartItem.Product.Price
            });
        }

        return order;
    }
}