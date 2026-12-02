using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.Notifications.MarkNotificationRead;

public sealed class MarkOrderNotificationReadHandler(AppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task Handle(int notificationId,
                             int recipientId,
                             CancellationToken cancellationToken)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        int affectedRows = await dbContext.OrderNotifications
                                          .Where(notification => notification.Id == notificationId &&
                                                                 notification.RecipientId == recipientId &&
                                                                 notification.ReadAt == null)
                                          .ExecuteUpdateAsync(setters => setters.SetProperty(notification => notification.ReadAt,
                                                                                             now),
                                                              cancellationToken);

        if (affectedRows > 0)
            return;

        bool exists = await dbContext.OrderNotifications
                                     .AnyAsync(notification => notification.Id == notificationId &&
                                                               notification.RecipientId == recipientId,
                                               cancellationToken);

        if (!exists)
            throw new NotificationNotFoundException();
    }
}