using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Users.LoginUser;

public static class LoginUserEndpoint
{
    public static IEndpointRouteBuilder MapLoginUserEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/users/login", LoginUser);

        return endpoints;
    }


    private static async Task<IResult> LoginUser(LoginUserRequest request,
                                                 IValidator<LoginUserRequest> validator,
                                                 LoginUserHandler handler,
                                                 CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid) return Results.ValidationProblem(validationResult.ToDictionary());

        try
        {
            LoginUserResponse response = await handler.Handle(request, cancellationToken);
            return Results.Ok(response);
        }
        catch (InvalidCredentialsException)
        {
            return Results.Unauthorized();
        }
    }
}