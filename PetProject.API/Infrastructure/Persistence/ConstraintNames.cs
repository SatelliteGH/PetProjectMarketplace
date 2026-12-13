namespace PetProject.API.Infrastructure.Persistence;

public static class ConstraintNames
{
    public const string ConversationBuyerSellerIndex = "IX_Conversations_BuyerId_SellerProfileId";

    public const string ChatMessageClientMessageIdIndex = "IX_ChatMessages_ConversationId_SenderId_ClientMessageId";

    public const string OrderIdempotencyKeyIndex = "IX_Orders_BuyerId_IdempotencyKey";
}
