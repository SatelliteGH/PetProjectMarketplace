using PetProject.API.Domain.Notifications;

namespace PetProject.API.Features.Orders.Notifications;

public sealed record OrderNotificationResponse(int Id,
                                               OrderNotificationType Type,
                                               int OrderId,
                                               int OrderItemId,
                                               DateTimeOffset CreatedAt);