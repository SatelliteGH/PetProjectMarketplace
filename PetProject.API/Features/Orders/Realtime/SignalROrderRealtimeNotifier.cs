using Microsoft.AspNetCore.SignalR;

namespace PetProject.API.Features.Orders.Realtime;

public sealed class SignalROrderRealtimeNotifier(IHubContext<OrderHub> hubContext) : IOrderRealtimeNotifier
{
    public async Task NotifySellersAsync(int orderId,
                                         IReadOnlyDictionary<int, int[]> orderItemIdsBySeller,
                                         CancellationToken cancellationToken)
    {
        foreach ((int sellerUserId, int[] orderItemIds) in orderItemIdsBySeller)
        {
            await hubContext.Clients
                            .User(sellerUserId.ToString())
                            .SendAsync("OrderItemsCreated", new { orderId, orderItemIds }, cancellationToken);

            // TODO: have a static class to store methods names as "OrderItemsCreated"
        }
    }
}