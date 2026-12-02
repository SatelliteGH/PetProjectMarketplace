using PetProject.API.Domain.Notifications;

namespace PetProject.API.Features.Orders.Notifications;

public interface IOrderNotificationWriter
{
    Task AddIfMissingAsync(int recipientId,
                           OrderNotificationType type,
                           int orderId,
                           int orderItemId,
                           CancellationToken cancellationToken);
}