using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.ConfirmOrderItem;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.ConfirmOrderItem;

[TestFixture]
[Category("Integration")]
public sealed class ConfirmOrderItemHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private ConfirmOrderItemHandler _sut = null!;
    private IOrderRealtimeNotifier _notifier = null!;
    private readonly ILogger<ConfirmOrderItemHandler> _logger = Substitute.For<ILogger<ConfirmOrderItemHandler>>();
    private readonly IOrderNotificationWriter _orderNotificationWriter =
        Substitute.For<IOrderNotificationWriter>();

    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IOrderRealtimeNotifier>();
        _sut = new ConfirmOrderItemHandler(_dbContext, _notifier, _logger, _orderNotificationWriter);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenItemIsPending_ConfirmsItem()
    {
        // Arrange
        (_, User seller, Order order, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Pending);

        // Act
        ConfirmOrderItemResponse response = await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.OrderId, Is.EqualTo(order.Id));
            Assert.That(response.OrderItemId, Is.EqualTo(item.Id));
            Assert.That(response.Status, Is.EqualTo(OrderStatus.Confirmed));
        });

        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Confirmed));
    }


    [Test]
    public async Task Handle_WhenItemIsPending_NotifiesBuyerAboutConfirmation()
    {
        // Arrange
        (User buyer, User seller, Order order, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Pending);

        // Act
        await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        await _notifier.Received(1)
                       .NotifyBuyerAboutConfirmedItemAsync(buyer.Id,
                                                           order.Id,
                                                           item.Id,
                                                           Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenItemIsAlreadyConfirmed_DoesNotNotifyBuyer()
    {
        // Arrange
        (_, User seller, _, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Confirmed);

        // Act
        await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        await _notifier.DidNotReceive()
                       .NotifyBuyerAboutConfirmedItemAsync(Arg.Any<int>(),
                                                           Arg.Any<int>(),
                                                           Arg.Any<int>(),
                                                           Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenNotificationFails_StillConfirmsItem()
    {
        // Arrange
        (_, User seller, Order order, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Pending);

        _notifier.NotifyBuyerAboutConfirmedItemAsync(Arg.Any<int>(),
                                                     Arg.Any<int>(),
                                                     Arg.Any<int>(),
                                                     Arg.Any<CancellationToken>())
                 .Returns(Task.FromException(new InvalidOperationException("SignalR is unavailable")));

        // Act
        ConfirmOrderItemResponse response = await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.OrderId, Is.EqualTo(order.Id));
            Assert.That(response.Status, Is.EqualTo(OrderStatus.Confirmed));
        });

        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Confirmed));
    }


    [Test]
    public async Task Handle_WhenItemIsAlreadyConfirmed_ReturnsConfirmedWithoutChanges()
    {
        // Arrange
        (_, User seller, _, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Confirmed);

        // Act
        ConfirmOrderItemResponse response = await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.OrderItemId, Is.EqualTo(item.Id));
            Assert.That(response.Status, Is.EqualTo(OrderStatus.Confirmed));
        });

        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Confirmed));
    }


    [Test]
    public async Task Handle_WhenItemBelongsToAnotherSeller_ThrowsOrderItemNotFoundException()
    {
        // Arrange
        (_, _, _, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Pending);
        User otherSeller = await OrderTestData.SeedSellerAsync(_dbContext, "other-seller@example.com");

        // Act & Assert
        await Assert.ThrowsAsync<OrderItemNotFoundException>(() => _sut.Handle(item.Id, otherSeller.Id, CancellationToken.None));

        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Pending));
    }


    [Test]
    public async Task Handle_WhenItemIsCancelled_ThrowsInvalidTransitionException()
    {
        // Arrange
        (_, User seller, _, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Cancelled);

        // Act & Assert
        InvalidOrderItemStatusTransitionException exception =
            (await Assert.ThrowsAsync<InvalidOrderItemStatusTransitionException>(() => _sut.Handle(item.Id, seller.Id, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(exception.Current, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(exception.Target, Is.EqualTo(OrderStatus.Confirmed));
        });
    }


    [Test]
    public async Task Handle_WhenProductIsMissing_ThrowsOrderItemNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(null, "Deleted product", 10m, 1, OrderStatus.Pending));

        OrderItem item = order.Items.Single();

        // Act & Assert
        await Assert.ThrowsAsync<OrderItemNotFoundException>(() => _sut.Handle(item.Id, seller.Id, CancellationToken.None));
    }


    private async Task<(User Buyer, User Seller, Order Order, OrderItem Item)> SeedOrderItemAsync(OrderStatus status)
    {
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(product.Id, product.Name, product.Price, 2, status));

        return (buyer, seller, order, order.Items.Single());
    }


    private async Task<OrderStatus> GetStatusAsync(int orderItemId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.OrderItems
                              .AsNoTracking()
                              .Where(item => item.Id == orderItemId)
                              .Select(item => item.Status)
                              .SingleAsync();
    }
}