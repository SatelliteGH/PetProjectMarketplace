using System.Security.Claims;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Chat.GetConversations;

public static class GetConversationsEndpoint
{
    public static void MapGetConversationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/conversations", GetConversations)
           .WithTags(ApiRouteTags.Chat)
           .WithSummary(nameof(GetConversations).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetConversations(ClaimsPrincipal user,
                                                        GetConversationsHandler handler,
                                                        CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        IReadOnlyList<ConversationListItemResponse> conversations =
            await handler.Handle(userId, cancellationToken);

        return Results.Ok(conversations);
    }
}
