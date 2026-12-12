using Microsoft.AspNetCore.Identity;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Users.LoginUser;
using PetProject.API.Features.Users.RegisterUser;
using PetProject.API.Features.Users.UpdateDisplayName;

namespace PetProject.API.Features.Users;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services)
    {
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginUserHandler>();
        services.AddScoped<UpdateDisplayNameHandler>();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        return services;
    }


    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder app)
    {
        app.MapRegisterUserEndpoint();
        app.MapLoginUserEndpoint();
        app.MapUpdateDisplayNameEndpoint();

        return app;
    }
}
