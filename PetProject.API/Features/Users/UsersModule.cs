using Microsoft.AspNetCore.Identity;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;

namespace PetProject.API.Features.Users;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services)
    {
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginUserHandler>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        return services;
    }


    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder app)
    {
        app.MapRegisterUserEndpoint();
        app.MapLoginUserEndpoint();

        return app;
    }
}
