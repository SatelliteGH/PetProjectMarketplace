using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Chat.SendMessage;

public static class SendMessageEndpoint
{
    public static void MapSendMessageEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/conversations/{conversationId:int}/messages", SendMessage)
           .WithTags(ApiRouteTags.Chat)
           .WithSummary(nameof(SendMessage).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> SendMessage(int conversationId,
                                                   [FromBody] SendMessageRequest request,
                                                   ClaimsPrincipal user,
                                                   IValidator<SendMessageRequest> validator,
                                                   SendMessageHandler handler,
                                                   CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        SendMessageResult result = await handler.Handle(userId, conversationId, request, cancellationToken);

        return result.IsNew
                   ? Results.Created($"/api/conversations/{conversationId}/messages", result.Message)
                   : Results.Ok(result.Message);
    }
}
