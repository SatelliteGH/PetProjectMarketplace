using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using PetProject.API.Features.Orders.Realtime;

namespace PetProject.Tests.Features.Orders.Realtime;

[TestFixture]
public sealed class SignalROrderRealtimeNotifierTests
{
    private IHubContext<OrderHub, IOrderClient> _hubContext = null!;
    private IHubClients<IOrderClient> _clients = null!;
    private IOrderClient _client = null!;
    private SignalROrderRealtimeNotifier _sut = null!;


    [SetUp]
    public void SetUp()
    {
        _hubContext = Substitute.For<IHubContext<OrderHub, IOrderClient>>();
        _clients = Substitute.For<IHubClients<IOrderClient>>();
        _client = Substitute.For<IOrderClient>();

        _hubContext.Clients.Returns(_clients);
        _clients.User(Arg.Any<string>()).Returns(_client);

        _sut = new SignalROrderRealtimeNotifier(_hubContext);
    }


    [Test]
    public async Task NotifySellersAsync_WhenSellersHaveItems_SendsCreatedNotificationToEachSeller()
    {
        // Arrange
        Dictionary<int, int[]> orderItemIdsBySeller = new()
        {
            [42] = [1, 2],
            [43] = [3],
        };

        // Act
        await _sut.NotifySellersAsync(7, orderItemIdsBySeller, CancellationToken.None);

        // Assert
        _clients.Received(1).User("42");
        _clients.Received(1).User("43");

        await _client.Received(1)
                     .OrderItemsCreated(Arg.Is<OrderItemsCreatedNotification>(notification =>
                         notification.OrderId == 7 && notification.OrderItemIds.SequenceEqual(new[] { 1, 2 })));

        await _client.Received(1)
                     .OrderItemsCreated(Arg.Is<OrderItemsCreatedNotification>(notification =>
                         notification.OrderId == 7 && notification.OrderItemIds.SequenceEqual(new[] { 3 })));
    }


    [Test]
    public async Task NotifyBuyerAboutConfirmedItemAsync_WhenCalled_SendsConfirmedNotificationToBuyer()
    {
        // Act
        await _sut.NotifyBuyerAboutConfirmedItemAsync(5, 7, 11, CancellationToken.None);

        // Assert
        _clients.Received(1).User("5");

        await _client.Received(1)
                     .OrderItemConfirmed(new OrderItemConfirmedNotification(7, 11));
    }


    [Test]
    public async Task NotifyAboutCancelledItemAsync_WhenCalled_SendsCancelledNotificationToBuyerAndSeller()
    {
        // Act
        await _sut.NotifyAboutCancelledItemAsync(5, 42, 7, 11, CancellationToken.None);

        // Assert
        _clients.Received(1).User("5");
        _clients.Received(1).User("42");

        await _client.Received(2)
                     .OrderItemCancelled(new OrderItemCancelledNotification(7, 11));
    }
}
