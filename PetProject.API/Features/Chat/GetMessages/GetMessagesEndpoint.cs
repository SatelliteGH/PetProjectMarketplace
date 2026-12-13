using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;
using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Chat.GetMessages;

public static class GetMessagesEndpoint
{
    public static void MapGetMessagesEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/conversations/{conversationId:int}/messages", GetMessages)
           .WithTags(ApiRouteTags.Chat)
           .WithSummary(nameof(GetMessages).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> GetMessages(int conversationId,
                                                   [AsParameters] GetMessagesRequest request,
                                                   ClaimsPrincipal user,
                                                   IValidator<GetMessagesRequest> validator,
                                                   GetMessagesHandler handler,
                                                   CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        CursorPage<ChatMessageResponse> page =
            await handler.Handle(userId, conversationId, request, cancellationToken);

        return Results.Ok(page);
    }
}
