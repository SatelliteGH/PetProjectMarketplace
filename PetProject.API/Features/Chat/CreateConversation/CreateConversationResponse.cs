namespace PetProject.API.Features.Chat.CreateConversation;

public sealed record CreateConversationResponse(int Id,
                                               int BuyerId,
                                               int SellerProfileId,
                                               DateTimeOffset CreatedAt,
                                               DateTimeOffset LastMessageAt);
