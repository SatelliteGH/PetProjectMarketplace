using PetProject.API.Features.Chat.CreateConversation;

namespace PetProject.API.Features.Chat;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<CreateConversationHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapChatModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateConversationEndpoint();

        return app;
    }
}
