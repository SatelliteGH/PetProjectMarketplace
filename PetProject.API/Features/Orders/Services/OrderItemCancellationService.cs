using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Orders.Services;

public sealed partial class OrderItemCancellationService(AppDbContext dbContext,
                                                         ILogger<OrderItemCancellationService> logger,
                                                         IOrderNotificationWriter orderNotificationWriter)
    : IOrderItemCancellationService
{
    /// <inheritdoc />
    public async Task<OrderStatus> CancelAsync(CancelableOrderItem orderItem, CancellationToken cancellationToken)
    {
        using Activity? activity = StartActivity(orderItem);

        try
        {
            OrderStatus status = await CancelCore(orderItem, activity, cancellationToken);

            activity?.SetStatus(ActivityStatusCode.Ok);

            return status;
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


    private static Activity? StartActivity(CancelableOrderItem orderItem)
    {
        Activity? activity = Telemetry.ActivitySource.StartActivity(OrderMetrics.CancelItem.ActivityName);
        activity?.SetTag("order.id", orderItem.OrderId);
        activity?.SetTag("order_item.id", orderItem.Id);

        return activity;
    }


    private static string? FailureReasonFor(Exception exception) => exception switch
    {
        InvalidOrderItemStatusTransitionException => OrderMetrics.FailureReasons.InvalidStatusTransition,
        _ => null,
    };


    private async Task<OrderStatus> CancelCore(CancelableOrderItem orderItem,
                                               Activity? activity,
                                               CancellationToken cancellationToken)
    {
        if (orderItem.Status == OrderStatus.Cancelled)
        {
            RecordAlreadyCancelled(orderItem);

            return OrderStatus.Cancelled;
        }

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
            {
                RecordAlreadyCancelled(orderItem);

                return OrderStatus.Cancelled;
            }

            throw new InvalidOrderItemStatusTransitionException(currentStatus, OrderStatus.Cancelled);
        }

        bool stockReleased = orderItem.ProductId.HasValue;

        if (stockReleased)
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

        if (orderItem.SellerProfileId is int sellerId)
        {
            await orderNotificationWriter.AddIfMissingAsync(sellerId,
                                                            OrderNotificationType.OrderItemCancelled,
                                                            orderItem.OrderId,
                                                            orderItem.Id,
                                                            cancellationToken);
        }

        await orderNotificationWriter.AddIfMissingAsync(orderItem.BuyerId,
                                                        OrderNotificationType.OrderItemCancelled,
                                                        orderItem.OrderId,
                                                        orderItem.Id,
                                                        cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        RecordCancelled(activity, orderItem, stockReleased);

        return OrderStatus.Cancelled;
    }


    private void RecordCancelled(Activity? activity, CancelableOrderItem orderItem, bool stockReleased)
    {
        OrderMetrics.ItemsCancelled.Add(1);
        activity?.SetTag("stock.released", stockReleased);
        LogOrderItemCancelled(orderItem.OrderId, orderItem.Id, orderItem.Quantity, stockReleased);
    }


    private void RecordAlreadyCancelled(CancelableOrderItem orderItem)
    {
        LogCancellationAlreadyApplied(orderItem.OrderId, orderItem.Id);
    }


    [LoggerMessage(LogLevel.Information,
                   "Order item {OrderItemId} of order {OrderId} cancelled, stock released: {StockReleased}, quantity: {Quantity}.")]
    partial void LogOrderItemCancelled(int orderId, int orderItemId, int quantity, bool stockReleased);


    [LoggerMessage(LogLevel.Information, "Cancellation of order item {OrderItemId} of order {OrderId} was already applied.")]
    partial void LogCancellationAlreadyApplied(int orderId, int orderItemId);


    [LoggerMessage(LogLevel.Warning, "Stock was not released for order item {OrderItemId}: product is missing.")]
    partial void LogStockReleaseSkipped(int orderItemId);
}
