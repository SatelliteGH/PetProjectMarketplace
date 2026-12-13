namespace PetProject.API.Infrastructure.Persistence;

public static class ConstraintNames
{
    public static class Cart
    {
        public const string Default = "UX_Carts_BuyerId_Default";
    }

    public static class Category
    {
        public const string Name = "IX_Categories_Name";
    }

    public static class ChatMessage
    {
        public const string ClientMessageId = "IX_ChatMessages_ConversationId_SenderId_ClientMessageId";
    }

    public static class Conversation
    {
        public const string BuyerSeller = "IX_Conversations_BuyerId_SellerProfileId";
    }

    public static class Order
    {
        public const string IdempotencyKey = "IX_Orders_BuyerId_IdempotencyKey";
    }

    public static class OrderNotification
    {
        public const string RecipientOrderItem = "IX_OrderNotifications_RecipientId_Type_OrderId_OrderItemId";
    }

    public static class Permission
    {
        public const string Code = "IX_Permissions_Code";
    }

    public static class Role
    {
        public const string Name = "IX_Roles_Name";
    }

    public static class User
    {
        public const string Email = "IX_Users_Email";
    }
}
