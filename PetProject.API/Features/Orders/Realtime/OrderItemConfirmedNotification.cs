namespace PetProject.API.Features.Orders.Realtime;

public sealed record OrderItemConfirmedNotification(int OrderId, int OrderItemId);
