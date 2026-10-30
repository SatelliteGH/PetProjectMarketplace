using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Authentication;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Users;

public static class DevelopmentAuth
{
    public static RouteGroupBuilder App_MapDevelopmentAuth(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/dev/auth").AllowAnonymous();

        group.MapPost("/login-as/{userRole:alpha}", AsUser);

        return group;
    }


    private static async Task<IResult> AsUser(string userRole,
                                              AppDbContext dbContext,
                                              IPasswordHasher<User> passwordHasher,
                                              IJwtTokenService tokenService,
                                              CancellationToken cancellationToken)
    {
        Role? role = await dbContext.Roles.SingleOrDefaultAsync(role => role.Name == userRole, cancellationToken);

        if (role is null)
            throw new RegistrationRoleNotFoundException(userRole);

        string email = $"test-{userRole.ToLowerInvariant()}@example.com";

        User? user = await dbContext.Users.FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

        if (user is null)
        {
            user = new User
            {
                Email = email,
                Role = role
            };
            user.PasswordHash = passwordHasher.HashPassword(user, "12345678");

            if (role.Name is "Seller")
            {
                user.SellerProfile = new SellerProfile
                {
                    StoreName = "Test Store",
                };
            }

            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        string token = tokenService.CreateToken(user.Id);
        return Results.Ok(new { accessToken = token });
    }
}