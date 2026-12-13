namespace PetProject.API.Features.Chat.GetConversations;

public sealed record ConversationListItemResponse(int Id,
                                                  int OtherPartyId,
                                                  string OtherPartyName,
                                                  bool IsBuyer,
                                                  DateTimeOffset LastMessageAt,
                                                  string? LastMessageBody,
                                                  int? LastMessageSenderId);
