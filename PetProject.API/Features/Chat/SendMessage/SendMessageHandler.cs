using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Features.Chat.GetMessages;
using PetProject.API.Features.Chat.Realtime;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Chat.SendMessage;

public sealed partial class SendMessageHandler(AppDbContext dbContext,
                                               TimeProvider timeProvider,
                                               IChatRealtimeNotifier chatRealtimeNotifier,
                                               ILogger<SendMessageHandler> logger)
{
    public async Task<SendMessageResult> Handle(int userId,
                                                int conversationId,
                                                SendMessageRequest request,
                                                CancellationToken cancellationToken)
    {
        Conversation? conversation = await dbContext.Conversations
                                                    .SingleOrDefaultAsync(c => c.Id == conversationId &&
                                                                               (c.BuyerId == userId || c.SellerProfileId == userId),
                                                                          cancellationToken);
        if (conversation == null)
            throw new ConversationNotFoundException();

        string body = request.Body.Trim();

        if (request.ClientMessageId is not null)
        {
            ChatMessage? existingMessage = await dbContext.ChatMessages
                                                          .AsNoTracking()
                                                          .FirstOrDefaultAsync(m => m.ConversationId == conversationId &&
                                                                                    m.SenderId == userId &&
                                                                                    m.ClientMessageId == request.ClientMessageId,
                                                                               cancellationToken);
            if (existingMessage != null)
            {
                if (existingMessage.Body != body)
                    throw new ChatMessageIdempotencyConflictException();

                return new SendMessageResult(ToResponse(existingMessage), false);
            }
        }

        try
        {
            DateTimeOffset now = timeProvider.GetUtcNow();
            ChatMessage message = new()
            {
                ConversationId = conversationId,
                SenderId = userId,
                Body = body,
                CreatedAt = now,
                ClientMessageId = request.ClientMessageId
            };

            conversation.LastMessageAt = now;

            dbContext.ChatMessages.Add(message);
            await dbContext.SaveChangesAsync(cancellationToken);

            ChatMessageResponse response = ToResponse(message);
            await NotifyParticipantsSafelyAsync(conversation, response);

            return new SendMessageResult(response, true);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation(ConstraintNames.ChatMessage.ClientMessageId))
        {
            dbContext.ChangeTracker.Clear();

            if (request.ClientMessageId is not null)
            {
                ChatMessage? existingMessageReRead = await dbContext.ChatMessages
                                                                    .AsNoTracking()
                                                                    .FirstOrDefaultAsync(m => m.ConversationId == conversationId &&
                                                                                              m.SenderId == userId &&
                                                                                              m.ClientMessageId == request.ClientMessageId,
                                                                                         CancellationToken.None);
                if (existingMessageReRead != null)
                {
                    if (existingMessageReRead.Body != body)
                        throw new ChatMessageIdempotencyConflictException();

                    return new SendMessageResult(ToResponse(existingMessageReRead), false);
                }
            }

            throw;
        }
    }


    private static ChatMessageResponse ToResponse(ChatMessage message)
    {
        return new ChatMessageResponse(message.Id,
                                       message.SenderId,
                                       message.Body,
                                       message.CreatedAt,
                                       message.ClientMessageId);
    }


    private async Task NotifyParticipantsSafelyAsync(Conversation conversation, ChatMessageResponse message)
    {
        try
        {
            await chatRealtimeNotifier.NotifyConversationMessageAsync([conversation.BuyerId, conversation.SellerProfileId],
                                                                      conversation.Id,
                                                                      message);
        }
        catch (Exception exception)
        {
            LogParticipantsNotificationFailed(exception, conversation.Id);
        }
    }


    [LoggerMessage(LogLevel.Warning, "Failed to notify participants of a chat message for conversation {ConversationId}.")]
    partial void LogParticipantsNotificationFailed(Exception exception, int conversationId);
}