namespace PetProject.API.Features.Chat.GetMessages;

public sealed record ChatMessageResponse(int Id,
                                         int SenderId,
                                         string Body,
                                         DateTimeOffset CreatedAt,
                                         Guid? ClientMessageId);
