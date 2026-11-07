using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Common;

namespace PetProject.API.Features.Users.LoginUser;

public static class LoginUserEndpoint
{
    public static IEndpointRouteBuilder MapLoginUserEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/users/login", LoginUser)
                 .WithTags(ApiRouteTags.Users);

        return endpoints;
    }


    private static async Task<IResult> LoginUser(LoginUserRequest request,
                                                 IValidator<LoginUserRequest> validator,
                                                 LoginUserHandler handler,
                                                 CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid) return Results.ValidationProblem(validationResult.ToDictionary());

        LoginUserResponse response = await handler.Handle(request, cancellationToken);
        return Results.Ok(response);
    }
}