namespace PetProject.API.Features.Orders.Realtime;

public sealed record OrderItemsCreatedNotification(int OrderId, int[] OrderItemIds);
