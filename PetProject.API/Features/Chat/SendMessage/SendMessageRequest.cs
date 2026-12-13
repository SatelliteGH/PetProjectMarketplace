namespace PetProject.API.Features.Chat.SendMessage;

public sealed record SendMessageRequest(string Body, Guid? ClientMessageId = null);
