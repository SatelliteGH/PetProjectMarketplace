using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Notifications;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.Notifications;

public sealed class OrderNotificationWriter(AppDbContext dbContext, TimeProvider timeProvider) : IOrderNotificationWriter
{
    public async Task AddIfMissingAsync(int recipientId,
                                        OrderNotificationType type,
                                        int orderId,
                                        int orderItemId,
                                        CancellationToken cancellationToken)
    {
        bool exists = dbContext.OrderNotifications
                               .Local
                               .Any(notification => notification.RecipientId == recipientId &&
                                                    notification.Type == type &&
                                                    notification.OrderId == orderId &&
                                                    notification.OrderItemId == orderItemId) ||
                      await dbContext.OrderNotifications
                                     .AnyAsync(notification => notification.RecipientId == recipientId &&
                                                               notification.Type == type &&
                                                               notification.OrderId == orderId &&
                                                               notification.OrderItemId == orderItemId,
                                               cancellationToken);

        if (exists)
            return;

        dbContext.OrderNotifications.Add(new OrderNotification
        {
            RecipientId = recipientId,
            Type = type,
            OrderId = orderId,
            OrderItemId = orderItemId,
            CreatedAt = timeProvider.GetUtcNow()
        });
    }
}