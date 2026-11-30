namespace PetProject.API.Features.Orders.Realtime;

public interface IOrderClient
{
    Task OrderItemsCreated(OrderItemsCreatedNotification notification);
    Task OrderItemConfirmed(OrderItemConfirmedNotification notification);
    Task OrderItemCancelled(OrderItemCancelledNotification notification);
}
