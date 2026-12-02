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
using PetProject.API.Features.Orders.SellerCancelOrderItem;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.SellerCancelOrderItem;

[TestFixture]
[Category("Integration")]
public sealed class SellerCancelOrderItemHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private SellerCancelOrderItemHandler _sut = null!;
    private IOrderRealtimeNotifier _notifier = null!;
    private readonly ILogger<OrderItemCancellationService> _logger =
        Substitute.For<ILogger<OrderItemCancellationService>>();
    private readonly ILogger<SellerCancelOrderItemHandler> _handlerLogger =
        Substitute.For<ILogger<SellerCancelOrderItemHandler>>();
    private readonly IOrderNotificationWriter _orderNotificationWriter =
        Substitute.For<IOrderNotificationWriter>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IOrderRealtimeNotifier>();
        _sut = new SellerCancelOrderItemHandler(_dbContext,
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
    public async Task Handle_WhenItemBelongsToSeller_CancelsItemAndReturnsStock()
    {
        // Arrange
        (User seller, Order order, OrderItem item, Product product) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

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
    public async Task Handle_WhenItemBelongsToSeller_NotifiesBuyerAndSellerAboutCancellation()
    {
        // Arrange
        (User seller, Order order, OrderItem item, _) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        // Act
        await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        await _notifier.Received(1)
                       .NotifyAboutCancelledItemAsync(order.BuyerId,
                                                      seller.Id,
                                                      order.Id,
                                                      item.Id,
                                                      Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenNotificationFails_StillCancelsItem()
    {
        // Arrange
        (User seller, _, OrderItem item, _) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        _notifier.NotifyAboutCancelledItemAsync(Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<int>(),
                                                Arg.Any<CancellationToken>())
                 .Returns(Task.FromException(new InvalidOperationException("SignalR is unavailable")));

        // Act
        CancelOrderItemResponse response = await _sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        Assert.That(response.Status, Is.EqualTo(OrderStatus.Cancelled));
        Assert.That(await GetStatusAsync(item.Id), Is.EqualTo(OrderStatus.Cancelled));
    }


    [Test]
    public async Task Handle_WhenItemBelongsToAnotherSeller_ThrowsOrderItemNotFoundException()
    {
        // Arrange
        (_, _, OrderItem item, Product product) = await SeedOrderItemAsync(OrderStatus.Pending, stock: 7);
        User otherSeller = await OrderTestData.SeedSellerAsync(_dbContext, "other-seller@example.com");

        // Act & Assert
        await Assert.ThrowsAsync<OrderItemNotFoundException>(() =>
                                                                 _sut.Handle(item.Id, otherSeller.Id, CancellationToken.None));

        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(OrderStatus.Pending));
            Assert.That(stock, Is.EqualTo(7));
        });

        await _notifier.DidNotReceive()
                       .NotifyAboutCancelledItemAsync(Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<int>(),
                                                      Arg.Any<CancellationToken>());
    }


    private async Task<(User Seller, Order Order, OrderItem Item, Product Product)>
        SeedOrderItemAsync(OrderStatus status, int stock = 10, int quantity = 1)
    {
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, stock: stock);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(product.Id,
                                                                           product.Name,
                                                                           product.Price,
                                                                           quantity,
                                                                           status));

        return (seller, order, order.Items.Single(), product);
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
}