using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Chat.GetMessages;

public sealed class GetMessagesHandler(AppDbContext dbContext)
{
    public async Task<CursorPage<ChatMessageResponse>> Handle(int userId,
                                                              int conversationId,
                                                              GetMessagesRequest request,
                                                              CancellationToken cancellationToken)
    {
        bool isParticipating = await dbContext.Conversations
                                              .AnyAsync(c => c.Id == conversationId &&
                                                             (c.BuyerId == userId || c.SellerProfileId == userId),
                                                        cancellationToken);

        if (!isParticipating)
            throw new ConversationNotFoundException();

        IQueryable<ChatMessage> messageQuery = dbContext.ChatMessages
                                                        .AsNoTracking()
                                                        .Where(m => m.ConversationId == conversationId);

        if (request.Cursor is not null)
        {
            if (CursorCodec.TryDecode(request.Cursor, out GetMessagesCursor? cursor))
            {
                messageQuery = messageQuery.Where(m => m.CreatedAt < cursor.CreatedAt || (m.CreatedAt == cursor.CreatedAt && m.Id < cursor.MessageId));
            }
            else
            {
                throw new InvalidCursorException();
            }
        }

        IQueryable<ChatMessageResponse> responses = messageQuery
                                                   .OrderByDescending(m => m.CreatedAt)
                                                   .ThenByDescending(m => m.Id)
                                                   .Select(m => new ChatMessageResponse(m.Id, m.SenderId, m.Body, m.CreatedAt, m.ClientMessageId));

        return await responses.ToCursorPageAsync(request.Limit,
                                                 item => CursorCodec.Encode(new GetMessagesCursor(item.CreatedAt, item.Id)),
                                                 cancellationToken);
    }


    private sealed record GetMessagesCursor(DateTimeOffset CreatedAt, int MessageId);
}