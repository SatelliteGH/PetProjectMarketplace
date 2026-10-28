using FluentValidation;
using FluentValidation.Results;
using PetProject.API.Domain.Exceptions;

namespace PetProject.API.Features.Users.RegisterUser;

public static class RegisterUserEndpoint
{
    public static void MapRegisterUserEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/users/register", RegisterUser);
    }

    private static async Task<IResult> RegisterUser(RegisterUserRequest request,
                                                    IValidator<RegisterUserRequest> validator,
                                                    RegisterUserHandler handler,
                                                    CancellationToken cancellationToken)
    {
        ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        try
        {
            int userId = await handler.Handle(request, cancellationToken);

            return Results.Created($"/api/users/{userId}", new { id = userId });
        }
        catch (UserAlreadyExistsException)
        {
            return Results.Conflict(new
            {
                error = "A user with this email already exists."
            });
        }
    }
}