using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Chat.CreateConversation;

public static class CreateConversationEndpoint
{
    public static void MapCreateConversationEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/conversations", CreateConversation)
           .WithTags(ApiRouteTags.Chat)
           .WithSummary(nameof(CreateConversation).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> CreateConversation([FromBody] CreateConversationRequest request,
                                                          ClaimsPrincipal user,
                                                          IValidator<CreateConversationRequest> validator,
                                                          CreateConversationHandler handler,
                                                          CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        CreateConversationResult result = await handler.Handle(userId, request, cancellationToken);

        return result.IsNew
                   ? Results.Created($"/api/conversations/{result.Conversation.Id}", result.Conversation)
                   : Results.Ok(result.Conversation);
    }
}
