using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.Notifications.GetNotifications;

public sealed class GetOrderNotificationsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<OrderNotificationResponse>> Handle(int recipientId,
                                                                       CancellationToken cancellationToken)
    {
        return await dbContext.OrderNotifications
                              .AsNoTracking()
                              .Where(notification => notification.RecipientId == recipientId &&
                                                     notification.ReadAt == null)
                              .OrderByDescending(notification => notification.CreatedAt)
                              .ThenByDescending(notification => notification.Id)
                              .Select(notification => new OrderNotificationResponse(notification.Id,
                                                                                    notification.Type,
                                                                                    notification.OrderId,
                                                                                    notification.OrderItemId,
                                                                                    notification.CreatedAt))
                              .ToListAsync(cancellationToken);
    }
}