namespace PetProject.API.Features.Orders.Realtime;

public sealed record OrderItemCancelledNotification(int OrderId, int OrderItemId);
