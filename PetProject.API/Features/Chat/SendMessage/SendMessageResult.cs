using PetProject.API.Features.Chat.GetMessages;

namespace PetProject.API.Features.Chat.SendMessage;

public sealed record SendMessageResult(ChatMessageResponse Message, bool IsNew);
