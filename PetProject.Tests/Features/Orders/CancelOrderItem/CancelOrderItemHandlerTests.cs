using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.CancelOrderItem;

[TestFixture]
[Category("Integration")]
public sealed class CancelOrderItemHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private CancelOrderItemHandler _sut = null!;
    private IOrderRealtimeNotifier _notifier = null!;
    private readonly ILogger<OrderItemCancellationService> _logger =
        Substitute.For<ILogger<OrderItemCancellationService>>();
    private readonly ILogger<CancelOrderItemHandler> _handlerLogger =
        Substitute.For<ILogger<CancelOrderItemHandler>>();
    private readonly IOrderNotificationWriter _orderNotificationWriter =
        Substitute.For<IOrderNotificationWriter>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IOrderRealtimeNotifier>();
        _sut = new CancelOrderItemHandler(_dbContext,
                                          new OrderItemCancellationService(_dbContext, _logger, _orderNotificationWriter),
                                          _notifier,
                                          _handlerLogger);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenItemIsPending_CancelsItemAndReturnsStock()
    {
        // Arrange
        (User buyer, _, Order order, OrderItem item, Product product) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.OrderId, Is.EqualTo(order.Id));
            Assert.That(response.OrderItemId, Is.EqualTo(item.Id));
            Assert.That(response.Status, Is.EqualTo(OrderStatus.Cancelled));
        });

        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(stock, Is.EqualTo(10));
        });
    }


    [Test]
    public async Task Handle_WhenItemIsPending_NotifiesBuyerAndSellerAboutCancellation()
    {
        // Arrange
        (User buyer, User seller, Order order, OrderItem item, _) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        // Act
        await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        await _notifier.Received(1)
                       .NotifyAboutCancelledItemAsync(buyer.Id,
                                                      seller.Id,
                                                      order.Id,
                                                      item.Id,
                                                      Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenNotificationFails_StillCancelsItem()
    {
        // Arrange
        (User buyer, _, _, OrderItem item, _) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        _notifier.NotifyAboutCancelledItemAsync(Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<CancellationToken>())
                 .Returns(Task.FromException(new InvalidOperationException("SignalR is unavailable")));

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(response.Status, Is.EqualTo(OrderStatus.Cancelled));
        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Cancelled));
    }


    [Test]
    public async Task Handle_WhenItemIsAlreadyCancelled_DoesNotReleaseStockTwice()
    {
        // Arrange
        (User buyer, _, _, OrderItem item, Product product) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(response.Status, Is.EqualTo(OrderStatus.Cancelled));
        Assert.That(await GetStockAsync(product.Id), Is.EqualTo(10));
    }


    [Test]
    public async Task Handle_WhenItemIsConfirmed_ThrowsInvalidTransitionException()
    {
        // Arrange
        (User buyer, _, _, OrderItem item, Product product) =
            await SeedOrderItemAsync(OrderStatus.Confirmed, stock: 7, quantity: 3);

        // Act & Assert
        InvalidOrderItemStatusTransitionException exception =
            (await Assert.ThrowsAsync<InvalidOrderItemStatusTransitionException>(() => _sut.Handle(item.Id, buyer.Id, CancellationToken.None)))!;

        Assert.Multiple(() =>
        {
            Assert.That(exception.Current, Is.EqualTo(OrderStatus.Confirmed));
            Assert.That(exception.Target, Is.EqualTo(OrderStatus.Cancelled));
        });

        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(OrderStatus.Confirmed));
            Assert.That(stock, Is.EqualTo(7));
        });
    }


    [Test]
    public async Task Handle_WhenOrderBelongsToAnotherBuyer_ThrowsOrderItemNotFoundException()
    {
        // Arrange
        (_, _, _, OrderItem item, Product product) = await SeedOrderItemAsync(OrderStatus.Pending, stock: 7);
        User stranger = await OrderTestData.SeedBuyerAsync(_dbContext, "stranger@example.com");

        // Act & Assert
        await Assert.ThrowsAsync<OrderItemNotFoundException>(() => _sut.Handle(item.Id, stranger.Id, CancellationToken.None));

        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(OrderStatus.Pending));
            Assert.That(stock, Is.EqualTo(7));
        });
    }


    [Test]
    public async Task Handle_WhenProductIsMissing_CancelsItemWithoutStockRelease()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(null, "Deleted product", 10m, 2, OrderStatus.Pending));

        OrderItem item = order.Items.Single();

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(response.Status, Is.EqualTo(OrderStatus.Cancelled));
        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Cancelled));

        await _notifier.DidNotReceive()
                       .NotifyAboutCancelledItemAsync(Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenCancelledConcurrently_ReleasesStockOnce()
    {
        // Arrange
        (User buyer, _, _, OrderItem item, Product product) = await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        await using AppDbContext firstContext = _database.CreateContext();
        await using AppDbContext secondContext = _database.CreateContext();

        AsyncBarrier barrier = new(participantCount: 2);

        CancelOrderItemHandler firstHandler =
            new(firstContext,
                new BarrierOrderItemCancellationService(new OrderItemCancellationService(firstContext, _logger, _orderNotificationWriter), barrier),
                _notifier,
                _handlerLogger);

        CancelOrderItemHandler secondHandler =
            new(secondContext,
                new BarrierOrderItemCancellationService(new OrderItemCancellationService(secondContext, _logger, _orderNotificationWriter), barrier),
                _notifier,
                _handlerLogger);

        // Act
        CancelOrderItemResponse[] responses = await Task.WhenAll(firstHandler.Handle(item.Id, buyer.Id, CancellationToken.None),
                                                                 secondHandler.Handle(item.Id, buyer.Id, CancellationToken.None));

        // Assert
        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(responses.Select(response => response.Status), Is.All.EqualTo(OrderStatus.Cancelled));
            Assert.That(status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(stock, Is.EqualTo(10));
        });
    }


    private async Task<(User Buyer, User Seller, Order Order, OrderItem Item, Product Product)>
        SeedOrderItemAsync(OrderStatus status, int stock = 10, int quantity = 1)
    {
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, stock: stock);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(product.Id, product.Name, product.Price, quantity, status));

        return (buyer, seller, order, order.Items.Single(), product);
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


    private async Task<int> GetStockAsync(int productId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Products
                              .AsNoTracking()
                              .Where(product => product.Id == productId)
                              .Select(product => product.Stock)
                              .SingleAsync();
    }


    private sealed class BarrierOrderItemCancellationService(IOrderItemCancellationService inner,
                                                             AsyncBarrier barrier) : IOrderItemCancellationService
    {
        public async Task<OrderStatus> CancelAsync(CancelableOrderItem orderItem, CancellationToken cancellationToken)
        {
            await barrier.SignalAndWaitAsync(cancellationToken);

            return await inner.CancelAsync(orderItem, cancellationToken);
        }
    }
}