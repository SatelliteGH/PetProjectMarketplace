using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Infrastructure.Persistence;
using PetProject.API.Observability;

namespace PetProject.API.Features.Orders.ConfirmOrderItem;

public sealed partial class ConfirmOrderItemHandler(AppDbContext dbContext,
                                                    IOrderRealtimeNotifier orderRealtimeNotifier,
                                                    ILogger<ConfirmOrderItemHandler> logger,
                                                    IOrderNotificationWriter orderNotificationWriter)
{
    public async Task<ConfirmOrderItemResponse> Handle(int orderItemId,
                                                       int sellerId,
                                                       CancellationToken cancellationToken)
    {
        using Activity? activity = Telemetry.ActivitySource.StartActivity(OrderMetrics.ConfirmItem.ActivityName);
        activity?.SetTag("user.id", sellerId);
        activity?.SetTag("order_item.id", orderItemId);

        try
        {
            ConfirmOrderItemResponse response = await ConfirmCore(orderItemId, sellerId, activity, cancellationToken);

            activity?.SetStatus(ActivityStatusCode.Ok);

            return response;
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


    private async Task<ConfirmOrderItemResponse> ConfirmCore(int orderItemId,
                                                             int sellerId,
                                                             Activity? activity,
                                                             CancellationToken cancellationToken)
    {
        OrderItem? orderItem = await dbContext.OrderItems
                                              .AsNoTracking()
                                              .Where(oi => oi.Id == orderItemId &&
                                                           oi.Product != null &&
                                                           oi.Product.SellerProfileId == sellerId)
                                              .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
            throw new OrderItemNotFoundException();

        activity?.SetTag("order.id", orderItem.OrderId);

        if (orderItem.Status == OrderStatus.Confirmed)
        {
            LogConfirmationAlreadyApplied(orderItem.OrderId, orderItem.Id);

            return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, orderItem.Status);
        }

        if (orderItem.Status != OrderStatus.Pending)
            throw new InvalidOrderItemStatusTransitionException(orderItem.Status, OrderStatus.Confirmed);

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        int affectedRows = await dbContext.OrderItems
                                          .Where(oi => oi.Id == orderItemId && oi.Status == OrderStatus.Pending)
                                          .ExecuteUpdateAsync(setters => setters.SetProperty(oi => oi.Status,
                                                                                             OrderStatus.Confirmed),
                                                              cancellationToken);

        if (affectedRows == 0)
        {
            OrderStatus currentStatus = await dbContext.OrderItems
                                                       .Where(oi => oi.Id == orderItemId)
                                                       .Select(oi => oi.Status)
                                                       .SingleAsync(cancellationToken);

            if (currentStatus != OrderStatus.Confirmed)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new InvalidOrderItemStatusTransitionException(currentStatus, OrderStatus.Confirmed);
            }

            LogConfirmationAlreadyApplied(orderItem.OrderId, orderItem.Id);

            await transaction.RollbackAsync(cancellationToken);
            return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, OrderStatus.Confirmed);
        }

        int buyerId = await dbContext.Orders
                                     .Where(order => order.Id == orderItem.OrderId)
                                     .Select(order => order.BuyerId)
                                     .SingleAsync(cancellationToken);

        await orderNotificationWriter.AddIfMissingAsync(buyerId,
                                                        OrderNotificationType.OrderItemConfirmed,
                                                        orderItem.OrderId,
                                                        orderItem.Id,
                                                        cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        OrderMetrics.ItemsConfirmed.Add(1);
        LogOrderItemConfirmed(orderItem.OrderId, orderItem.Id, sellerId);

        await NotifyBuyerSafelyAsync(buyerId, orderItem.OrderId, orderItem.Id);

        return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, OrderStatus.Confirmed);
    }


    private async Task NotifyBuyerSafelyAsync(int buyerId, int orderId, int orderItemId)
    {
        try
        {
            await orderRealtimeNotifier.NotifyBuyerAboutConfirmedItemAsync(buyerId,
                                                                           orderId,
                                                                           orderItemId,
                                                                           CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogBuyerNotificationFailed(exception, orderItemId);
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.NotificationFailed);
        }
    }


    private static string? FailureReasonFor(Exception exception) => exception switch
    {
        OrderItemNotFoundException => OrderMetrics.FailureReasons.OrderItemNotFound,
        InvalidOrderItemStatusTransitionException => OrderMetrics.FailureReasons.InvalidStatusTransition,
        _ => null,
    };


    [LoggerMessage(LogLevel.Information, "Order item {OrderItemId} of order {OrderId} confirmed by seller {SellerId}.")]
    partial void LogOrderItemConfirmed(int orderId, int orderItemId, int sellerId);


    [LoggerMessage(LogLevel.Information,
                   "Confirmation of order item {OrderItemId} of order {OrderId} was already applied.")]
    partial void LogConfirmationAlreadyApplied(int orderId, int orderItemId);


    [LoggerMessage(LogLevel.Warning, "Failed to notify buyer about confirmation of order item {OrderItemId}.")]
    partial void LogBuyerNotificationFailed(Exception exception, int orderItemId);
}
