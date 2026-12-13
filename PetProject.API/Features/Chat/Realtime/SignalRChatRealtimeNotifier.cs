using Microsoft.AspNetCore.SignalR;
using PetProject.API.Features.Chat.GetMessages;

namespace PetProject.API.Features.Chat.Realtime;

public sealed class SignalRChatRealtimeNotifier(IHubContext<ChatHub, IChatClient> hubContext)
    : IChatRealtimeNotifier
{
    public Task NotifyConversationMessageAsync(IReadOnlyCollection<int> participantIds,
                                               int conversationId,
                                               ChatMessageResponse message)
    {
        ConversationMessageNotification notification = new(conversationId, message);

        return Task.WhenAll(participantIds.Select(participantId => hubContext.Clients
                                                                              .User(participantId.ToString())
                                                                              .ConversationMessageCreated(notification)));
    }
}
