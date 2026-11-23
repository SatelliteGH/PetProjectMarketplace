using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.CancelOrderItem;

public sealed partial class CancelOrderItemHandler(AppDbContext dbContext,
                                                   ILogger<CancelOrderItemHandler> logger)
{
    public async Task<CancelOrderItemResponse> Handle(int orderItemId,
                                                      int buyerId,
                                                      CancellationToken cancellationToken)
    {
        var orderItem = await dbContext.OrderItems
                                       .Where(oi => oi.Id == orderItemId && oi.Order.BuyerId == buyerId)
                                       .Select(oi => new { oi.Id, oi.OrderId, oi.Status, oi.ProductId, oi.Quantity })
                                       .SingleOrDefaultAsync(cancellationToken);

        if (orderItem == null)
            throw new OrderItemNotFoundException();

        if (orderItem.Status == OrderStatus.Cancelled)
            return new CancelOrderItemResponse(orderItem.OrderId, orderItemId, OrderStatus.Cancelled);

        if (orderItem.Status != OrderStatus.Pending)
            throw new InvalidOrderItemStatusTransitionException(orderItem.Status, OrderStatus.Cancelled);

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        int affectedRows = await dbContext.OrderItems
                                          .Where(oi => oi.Id == orderItemId && oi.Status == OrderStatus.Pending)
                                          .ExecuteUpdateAsync(setters => setters.SetProperty(oi => oi.Status,
                                                                                             OrderStatus.Cancelled),
                                                              cancellationToken);

        if (affectedRows == 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            OrderStatus currentStatus = await dbContext.OrderItems
                                                       .AsNoTracking()
                                                       .Where(oi => oi.Id == orderItemId)
                                                       .Select(oi => oi.Status)
                                                       .SingleAsync(cancellationToken);

            if (currentStatus == OrderStatus.Cancelled)
                return new CancelOrderItemResponse(orderItem.OrderId, orderItemId, currentStatus);

            throw new InvalidOrderItemStatusTransitionException(currentStatus, OrderStatus.Cancelled);
        }

        if (orderItem.ProductId.HasValue)
        {
            await dbContext.Products
                           .Where(p => p.Id == orderItem.ProductId)
                           .ExecuteUpdateAsync(setter => setter.SetProperty(p => p.Stock, p => p.Stock + orderItem.Quantity),
                                               cancellationToken);
        }
        else
        {
            LogStockReleaseSkipped(orderItemId);
        }

        await transaction.CommitAsync(cancellationToken);
        return new CancelOrderItemResponse(orderItem.OrderId, orderItemId, OrderStatus.Cancelled);
    }


    [LoggerMessage(LogLevel.Warning, "Stock was not released for order item {OrderItemId}: product is missing.")]
    partial void LogStockReleaseSkipped(int orderItemId);
}