using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Chat;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Chat.GetConversations;

public sealed class GetConversationsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ConversationListItemResponse>> Handle(int userId,
                                                                          CancellationToken cancellationToken)
    {
        IQueryable<Conversation> conversations =
            dbContext.Conversations
                     .AsNoTracking()
                     .Where(c => c.BuyerId == userId || c.SellerProfileId == userId)
                     .OrderByDescending(c => c.LastMessageAt)
                     .ThenByDescending(c => c.Id);

        IQueryable<ConversationListItemResponse> query =
            conversations
               .Select(c => new
                {
                    Conversation = c,
                    LastMessage = dbContext.ChatMessages
                                           .Where(cm => cm.ConversationId == c.Id)
                                           .OrderByDescending(cm => cm.CreatedAt)
                                           .ThenByDescending(cm => cm.Id)
                                           .FirstOrDefault(),
                    IsBuyer = c.BuyerId == userId
                })
               .Select(cw => new ConversationListItemResponse(Id: cw.Conversation.Id,
                                                              OtherPartyId: cw.IsBuyer
                                                                  ? cw.Conversation.SellerProfileId
                                                                  : cw.Conversation.BuyerId,
                                                              OtherPartyName: cw.IsBuyer
                                                                  ? cw.Conversation.SellerProfile.StoreName
                                                                  : cw.Conversation.Buyer.DisplayName,
                                                              IsBuyer: cw.IsBuyer,
                                                              LastMessageAt: cw.Conversation.LastMessageAt,
                                                              // As it will be translated to SQL, we can ignore runtime null ref exception.
                                                              // db will fill it with NULL
                                                              LastMessageBody: cw.LastMessage!.Body,
                                                              LastMessageSenderId: cw.LastMessage!.SenderId));
        return await query.ToListAsync(cancellationToken);
    }
}