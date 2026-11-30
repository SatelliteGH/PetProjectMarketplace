using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.CancelOrderItem;

public sealed partial class CancelOrderItemHandler(AppDbContext dbContext,
                                                   IOrderItemCancellationService cancellationService,
                                                   IOrderRealtimeNotifier orderRealtimeNotifier,
                                                   ILogger<CancelOrderItemHandler> logger)
{
    public async Task<CancelOrderItemResponse> Handle(int orderItemId,
                                                      int buyerId,
                                                      CancellationToken cancellationToken)
    {
        var orderItem = await dbContext.OrderItems
                                       .Where(oi => oi.Id == orderItemId &&
                                                    oi.Order.BuyerId == buyerId)
                                       .Select(oi => new
                                        {
                                            CancelableOrderItem = new CancelableOrderItem(oi.Id,
                                                                                          oi.OrderId,
                                                                                          oi.Status,
                                                                                          oi.ProductId,
                                                                                          oi.Quantity),
                                            SellerProfileId = (int?)oi.Product!.SellerProfileId
                                        })
                                       .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
        {
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.OrderItemNotFound);
            throw new OrderItemNotFoundException();
        }

        OrderStatus status = await cancellationService.CancelAsync(orderItem.CancelableOrderItem, cancellationToken);

        if (orderItem.SellerProfileId is int sellerId)
        {
            await NotifyAboutCancellationSafelyAsync(buyerId,
                                                     sellerId,
                                                     orderItem.CancelableOrderItem.OrderId,
                                                     orderItem.CancelableOrderItem.Id);
        }

        return new CancelOrderItemResponse(orderItem.CancelableOrderItem.OrderId, orderItem.CancelableOrderItem.Id, status);
    }


    private async Task NotifyAboutCancellationSafelyAsync(int buyerId,
                                                          int sellerId,
                                                          int orderId,
                                                          int orderItemId)
    {
        try
        {
            await orderRealtimeNotifier.NotifyAboutCancelledItemAsync(buyerId,
                                                                      sellerId,
                                                                      orderId,
                                                                      orderItemId,
                                                                      CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogCancellationNotificationFailed(exception, orderItemId);
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.NotificationFailed);
        }
    }


    [LoggerMessage(LogLevel.Warning, "Failed to notify about cancellation of order item {OrderItemId}.")]
    partial void LogCancellationNotificationFailed(Exception exception, int orderItemId);
}