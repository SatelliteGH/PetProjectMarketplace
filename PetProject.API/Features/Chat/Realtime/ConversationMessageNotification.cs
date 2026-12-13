using PetProject.API.Features.Chat.GetMessages;

namespace PetProject.API.Features.Chat.Realtime;

public sealed record ConversationMessageNotification(int ConversationId, ChatMessageResponse Message);
