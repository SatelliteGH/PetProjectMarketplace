using PetProject.API.Domain.Notifications;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Infrastructure;

public static class NotificationTestData
{
    public static async Task<OrderNotification> SeedNotificationAsync(AppDbContext dbContext,
                                                                 int recipientId,
                                                                 OrderNotificationType type,
                                                                 int orderId,
                                                                 int orderItemId,
                                                                 DateTimeOffset createdAt,
                                                                 DateTimeOffset? readAt = null)
    {
        OrderNotification notification = new()
        {
            RecipientId = recipientId,
            Type = type,
            OrderId = orderId,
            OrderItemId = orderItemId,
            CreatedAt = createdAt,
            ReadAt = readAt
        };

        dbContext.OrderNotifications.Add(notification);
        await dbContext.SaveChangesAsync();

        return notification;
    }
}