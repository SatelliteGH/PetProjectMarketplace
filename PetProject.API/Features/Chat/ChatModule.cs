using PetProject.API.Features.Chat.CreateConversation;
using PetProject.API.Features.Chat.GetConversations;

namespace PetProject.API.Features.Chat;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<CreateConversationHandler>();
        services.AddScoped<GetConversationsHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapChatModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateConversationEndpoint();
        app.MapGetConversationsEndpoint();

        return app;
    }
}
