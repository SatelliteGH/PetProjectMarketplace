namespace PetProject.API.Features.Chat.Realtime;

public interface IChatClient
{
    Task ConversationMessageCreated(ConversationMessageNotification notification);
}
