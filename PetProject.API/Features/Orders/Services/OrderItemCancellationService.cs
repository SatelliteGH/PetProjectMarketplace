using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.Services;

public sealed partial class OrderItemCancellationService(AppDbContext dbContext,
                                                         ILogger<OrderItemCancellationService> logger)
    : IOrderItemCancellationService
{
    /// <inheritdoc />
    public async Task<OrderStatus> CancelAsync(CancelableOrderItem orderItem, CancellationToken cancellationToken)
    {
        if (orderItem.Status == OrderStatus.Cancelled)
            return OrderStatus.Cancelled;

        if (orderItem.Status != OrderStatus.Pending)
            throw new InvalidOrderItemStatusTransitionException(orderItem.Status, OrderStatus.Cancelled);

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        int affectedRows = await dbContext.OrderItems
                                          .Where(oi => oi.Id == orderItem.Id && oi.Status == OrderStatus.Pending)
                                          .ExecuteUpdateAsync(setters => setters.SetProperty(oi => oi.Status,
                                                                                             OrderStatus.Cancelled),
                                                              cancellationToken);

        if (affectedRows == 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            OrderStatus currentStatus = await dbContext.OrderItems
                                                       .Where(oi => oi.Id == orderItem.Id)
                                                       .Select(oi => oi.Status)
                                                       .SingleAsync(cancellationToken);

            if (currentStatus == OrderStatus.Cancelled)
                return OrderStatus.Cancelled;

            throw new InvalidOrderItemStatusTransitionException(currentStatus, OrderStatus.Cancelled);
        }

        if (orderItem.ProductId.HasValue)
        {
            await dbContext.Products
                           .Where(product => product.Id == orderItem.ProductId)
                           .ExecuteUpdateAsync(setters => setters.SetProperty(product => product.Stock,
                                                                              product => product.Stock + orderItem.Quantity),
                                               cancellationToken);
        }
        else
        {
            LogStockReleaseSkipped(orderItem.Id);
        }

        await transaction.CommitAsync(cancellationToken);

        return OrderStatus.Cancelled;
    }


    [LoggerMessage(LogLevel.Warning, "Stock was not released for order item {OrderItemId}: product is missing.")]
    partial void LogStockReleaseSkipped(int orderItemId);
}
