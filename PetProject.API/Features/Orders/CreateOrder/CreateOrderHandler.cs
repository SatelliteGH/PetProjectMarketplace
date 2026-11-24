using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.CreateOrder;

public sealed partial class CreateOrderHandler(AppDbContext dbContext,
                                               TimeProvider timeProvider,
                                               IOrderRealtimeNotifier orderRealtimeNotifier,
                                               ILogger<CreateOrderHandler> logger)
{
    public async Task<CreateOrderResult> Handle(int buyerId,
                                                CreateOrderRequest request,
                                                string? idempotencyKey,
                                                CancellationToken cancellationToken)
    {
        if (idempotencyKey is not null)
        {
            int? existingOrderId = await FindOrderIdAsync(buyerId, idempotencyKey, cancellationToken);

            if (existingOrderId is not null)
                return new CreateOrderResult(existingOrderId.Value, IsNew: false);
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
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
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
                    return new CreateOrderResult(orderId.Value, IsNew: false);
                }
            }

            throw;
        }

        await NotifySellersSafelyAsync(order, cartItems);

        return new CreateOrderResult(order.Id, IsNew: true);
    }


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