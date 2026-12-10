using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Chat;

public class ChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? ClientMessageId { get; set; }
}
