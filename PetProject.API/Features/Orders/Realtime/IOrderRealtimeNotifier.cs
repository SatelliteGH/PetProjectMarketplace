namespace PetProject.API.Features.Orders.Realtime;

public interface IOrderRealtimeNotifier
{
    Task NotifySellersAsync(int orderId, IReadOnlyDictionary<int, int[]> orderItemIdsBySeller);

    Task NotifyBuyerAboutConfirmedItemAsync(int buyerId, int orderId, int orderItemId);

    Task NotifyAboutCancelledItemAsync(int buyerId, int sellerId, int orderId, int orderItemId);
}
