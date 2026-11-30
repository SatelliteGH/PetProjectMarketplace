using Microsoft.AspNetCore.SignalR;

namespace PetProject.API.Features.Orders.Realtime;

public sealed class SignalROrderRealtimeNotifier(IHubContext<OrderHub, IOrderClient> hubContext)
    : IOrderRealtimeNotifier
{
    public async Task NotifySellersAsync(int orderId,
                                         IReadOnlyDictionary<int, int[]> orderItemIdsBySeller,
                                         CancellationToken cancellationToken)
    {
        foreach ((int sellerUserId, int[] orderItemIds) in orderItemIdsBySeller)
        {
            await hubContext.Clients
                            .User(sellerUserId.ToString())
                            .OrderItemsCreated(new OrderItemsCreatedNotification(orderId, orderItemIds));
        }
    }


    public Task NotifyBuyerAboutConfirmedItemAsync(int buyerId,
                                                   int orderId,
                                                   int orderItemId,
                                                   CancellationToken cancellationToken)
    {
        return hubContext.Clients
                        .User(buyerId.ToString())
                        .OrderItemConfirmed(new OrderItemConfirmedNotification(orderId, orderItemId));
    }


    public Task NotifyAboutCancelledItemAsync(int buyerId,
                                              int sellerId,
                                              int orderId,
                                              int orderItemId,
                                              CancellationToken cancellationToken)
    {
        OrderItemCancelledNotification notification = new(orderId, orderItemId);

        return Task.WhenAll(hubContext.Clients
                                       .User(buyerId.ToString())
                                       .OrderItemCancelled(notification),
                            hubContext.Clients
                                       .User(sellerId.ToString())
                                       .OrderItemCancelled(notification));
    }
}
