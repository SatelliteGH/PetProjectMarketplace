using Microsoft.EntityFrameworkCore;
using Npgsql;
using PetProject.API.Domain.Chat;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Chat.CreateConversation;

public sealed class CreateConversationHandler(AppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<CreateConversationResult> Handle(int buyerId,
                                                       CreateConversationRequest request,
                                                       CancellationToken cancellationToken)
    {
        if (request.SellerProfileId == buyerId)
            throw new SelfConversationNotAllowedException();

        Conversation? conversation = await dbContext.Conversations
                                                    .AsNoTracking()
                                                    .SingleOrDefaultAsync(c => c.BuyerId == buyerId && c.SellerProfileId == request.SellerProfileId,
                                                                          cancellationToken);
        if (conversation is not null)
        {
            return new CreateConversationResult(ToResponse(conversation), false);
        }

        bool sellerProfileExists = await dbContext.SellerProfiles
                                                  .AsNoTracking()
                                                  .AnyAsync(s => s.UserId == request.SellerProfileId, cancellationToken);

        if (!sellerProfileExists)
            throw new ChatSellerNotFoundException();

        DateTimeOffset now = timeProvider.GetUtcNow();
        Conversation newConversation = new()
        {
            BuyerId = buyerId,
            SellerProfileId = request.SellerProfileId,
            CreatedAt = now,
            LastMessageAt = now
        };
        try
        {
            dbContext.Conversations.Add(newConversation);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new CreateConversationResult(ToResponse(newConversation), true);
        }
        catch (DbUpdateException exception) when (IsConversationUniqueViolation(exception))
        {
            dbContext.ChangeTracker.Clear();

            Conversation? existingConversation = await dbContext.Conversations
                                                                .AsNoTracking()
                                                                .SingleOrDefaultAsync(c => c.BuyerId == buyerId && c.SellerProfileId == request.SellerProfileId,
                                                                                      CancellationToken.None);

            if (existingConversation is not null)
            {
                return new CreateConversationResult(ToResponse(existingConversation), false);
            }

            throw new ConversationNotFoundException();
        }
    }


    private static CreateConversationResponse ToResponse(Conversation conversation)
    {
        return new CreateConversationResponse(conversation.Id,
                                              conversation.BuyerId,
                                              conversation.SellerProfileId,
                                              conversation.CreatedAt,
                                              conversation.LastMessageAt);
    }


    private static bool IsConversationUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Conversations_BuyerId_SellerProfileId"
        };
    }
}