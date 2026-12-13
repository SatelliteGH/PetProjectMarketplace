using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using PetProject.API.Features.Chat.GetMessages;
using PetProject.API.Features.Chat.Realtime;

namespace PetProject.Tests.Features.Chat.Realtime;

[TestFixture]
public sealed class SignalRChatRealtimeNotifierTests
{
    private IHubContext<ChatHub, IChatClient> _hubContext = null!;
    private IHubClients<IChatClient> _clients = null!;
    private IChatClient _client = null!;
    private SignalRChatRealtimeNotifier _sut = null!;


    [SetUp]
    public void SetUp()
    {
        _hubContext = Substitute.For<IHubContext<ChatHub, IChatClient>>();
        _clients = Substitute.For<IHubClients<IChatClient>>();
        _client = Substitute.For<IChatClient>();

        _hubContext.Clients.Returns(_clients);
        _clients.User(Arg.Any<string>()).Returns(_client);

        _sut = new SignalRChatRealtimeNotifier(_hubContext);
    }


    [Test]
    public async Task NotifyConversationMessageAsync_WhenCalled_SendsCreatedNotificationToEachParticipant()
    {
        // Arrange
        ChatMessageResponse message = new(11, 5, "hello", DateTimeOffset.UtcNow, null);
        int[] participantIds = [5, 42];

        // Act
        await _sut.NotifyConversationMessageAsync(participantIds, 7, message);

        // Assert
        _clients.Received(1).User("5");
        _clients.Received(1).User("42");

        await _client.Received(2)
                     .ConversationMessageCreated(Arg.Is<ConversationMessageNotification>(notification =>
                         notification.ConversationId == 7 && notification.Message == message));
    }
}
