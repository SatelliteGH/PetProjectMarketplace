using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Domain.Users;

public enum UserType
{
    Buyer,
    Seller,
    Admin
}

public class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = $"User-{Guid.NewGuid():N}";

    public string PasswordHash { get; set; } = string.Empty;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public SellerProfile? SellerProfile { get; set; }

    public ICollection<Cart> Carts { get; set; } = new List<Cart>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<OrderNotification> Notifications { get; set; } = new List<OrderNotification>();

    public ICollection<Conversation> BuyerConversations { get; set; } = new List<Conversation>();
    public ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
}