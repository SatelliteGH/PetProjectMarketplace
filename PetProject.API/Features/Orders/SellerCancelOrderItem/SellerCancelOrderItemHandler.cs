using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.SellerCancelOrderItem;

public sealed partial class SellerCancelOrderItemHandler(AppDbContext dbContext,
                                                         IOrderItemCancellationService cancellationService,
                                                         IOrderRealtimeNotifier orderRealtimeNotifier,
                                                         ILogger<SellerCancelOrderItemHandler> logger)
{
    public async Task<CancelOrderItemResponse> Handle(int orderItemId,
                                                      int sellerId,
                                                      CancellationToken cancellationToken)
    {
        CancelableOrderItem? orderItem = await dbContext.OrderItems
                                                        .Where(oi => oi.Id == orderItemId &&
                                                                     oi.Product != null &&
                                                                     oi.Product.SellerProfileId == sellerId)
                                                        .Select(oi => new CancelableOrderItem(oi.Id,
                                                                                              oi.OrderId,
                                                                                              oi.Status,
                                                                                              oi.ProductId,
                                                                                              oi.Quantity,
                                                                                              BuyerId: oi.Order.BuyerId,
                                                                                              SellerProfileId: sellerId))
                                                        .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
        {
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.OrderItemNotFound);
            throw new OrderItemNotFoundException();
        }

        OrderStatus status = await cancellationService.CancelAsync(orderItem, cancellationToken);

        await NotifyAboutCancellationSafelyAsync(orderItem.BuyerId,
                                                 sellerId,
                                                 orderItem.OrderId,
                                                 orderItem.Id);

        return new CancelOrderItemResponse(orderItem.OrderId, orderItem.Id, status);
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