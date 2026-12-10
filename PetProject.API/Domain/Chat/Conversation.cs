using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Chat;

public class Conversation
{
    public int Id { get; set; }

    public int BuyerId { get; set; }
    public User Buyer { get; set; } = null!;

    public int SellerProfileId { get; set; }
    public SellerProfile SellerProfile { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastMessageAt { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
