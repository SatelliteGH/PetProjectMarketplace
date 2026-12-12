using System.Security.Claims;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using PetProject.API.Common;
using PetProject.API.Common.Extensions;

namespace PetProject.API.Features.Users.UpdateDisplayName;

public static class UpdateDisplayNameEndpoint
{
    public static void MapUpdateDisplayNameEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/users/me/display-name", UpdateDisplayName)
           .WithTags(ApiRouteTags.Users)
           .WithSummary(nameof(UpdateDisplayName).ToDisplayName())
           .RequireAuthorization();
    }


    private static async Task<IResult> UpdateDisplayName([FromBody] UpdateDisplayNameRequest request,
                                                         ClaimsPrincipal user,
                                                         IValidator<UpdateDisplayNameRequest> validator,
                                                         UpdateDisplayNameHandler handler,
                                                         CancellationToken cancellationToken)
    {
        string? userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return Results.Unauthorized();

        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return Results.ValidationProblem(validationResult.ToDictionary());

        await handler.Handle(userId, request, cancellationToken);

        return Results.NoContent();
    }
}
