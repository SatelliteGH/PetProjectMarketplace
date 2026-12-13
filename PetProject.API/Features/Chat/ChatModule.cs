using PetProject.API.Features.Chat.CreateConversation;
using PetProject.API.Features.Chat.GetConversations;
using PetProject.API.Features.Chat.GetMessages;
using PetProject.API.Features.Chat.SendMessage;

namespace PetProject.API.Features.Chat;

public static class ChatModule
{
    public static IServiceCollection AddChatModule(this IServiceCollection services)
    {
        services.AddScoped<CreateConversationHandler>();
        services.AddScoped<GetConversationsHandler>();
        services.AddScoped<GetMessagesHandler>();
        services.AddScoped<SendMessageHandler>();

        return services;
    }


    public static IEndpointRouteBuilder MapChatModule(this IEndpointRouteBuilder app)
    {
        app.MapCreateConversationEndpoint();
        app.MapGetConversationsEndpoint();
        app.MapGetMessagesEndpoint();
        app.MapSendMessageEndpoint();

        return app;
    }
}
