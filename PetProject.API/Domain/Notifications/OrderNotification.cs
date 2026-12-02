using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Notifications;

public enum OrderNotificationType
{
    OrderItemsCreated,
    OrderItemConfirmed,
    OrderItemCancelled
}

public class OrderNotification
{
    public int Id { get; set; }

    public int RecipientId { get; set; }
    public User Recipient { get; set; } = null!;

    public OrderNotificationType Type { get; set; }

    public int OrderId { get; set; }

    public int OrderItemId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ReadAt { get; set; }
}