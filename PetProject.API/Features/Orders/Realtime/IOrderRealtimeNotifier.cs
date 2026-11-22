namespace PetProject.API.Features.Orders.Realtime;

public interface IOrderRealtimeNotifier
{
    Task NotifySellersAsync(int orderId,
                            IReadOnlyDictionary<int, int[]> orderItemIdsBySeller,
                            CancellationToken cancellationToken);
}
