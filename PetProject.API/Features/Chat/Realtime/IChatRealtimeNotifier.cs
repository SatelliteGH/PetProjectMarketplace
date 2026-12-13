using PetProject.API.Features.Chat.GetMessages;

namespace PetProject.API.Features.Chat.Realtime;

public interface IChatRealtimeNotifier
{
    Task NotifyConversationMessageAsync(IReadOnlyCollection<int> participantIds,
                                        int conversationId,
                                        ChatMessageResponse message);
}
