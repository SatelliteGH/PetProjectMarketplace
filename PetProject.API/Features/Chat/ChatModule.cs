using PetProject.API.Features.Chat.CreateConversation;
using PetProject.API.Features.Chat.GetConversations;
using PetProject.API.Features.Chat.GetMessages;

namespace PetProject.API.Features.Chat;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<CreateConversationHandler>();
        services.AddScoped<GetConversationsHandler>();
        services.AddScoped<GetMessagesHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapChatModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateConversationEndpoint();
        app.MapGetConversationsEndpoint();
        app.MapGetMessagesEndpoint();

        return app;
    }
}
