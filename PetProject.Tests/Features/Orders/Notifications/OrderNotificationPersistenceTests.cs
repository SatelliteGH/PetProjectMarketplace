using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Notifications;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.ConfirmOrderItem;
using PetProject.API.Features.Orders.CreateOrder;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Features.Orders.SellerCancelOrderItem;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.Notifications;

[TestFixture]
[Category("Integration")]
public sealed class OrderNotificationPersistenceTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private IOrderRealtimeNotifier _notifier = null!;
    private OrderNotificationWriter _writer = null!;
    private readonly ILogger<CreateOrderHandler> _createOrderLogger =
        Substitute.For<ILogger<CreateOrderHandler>>();
    private readonly ILogger<ConfirmOrderItemHandler> _confirmOrderItemLogger =
        Substitute.For<ILogger<ConfirmOrderItemHandler>>();
    private readonly ILogger<OrderItemCancellationService> _cancellationServiceLogger =
        Substitute.For<ILogger<OrderItemCancellationService>>();
    private readonly ILogger<CancelOrderItemHandler> _cancelOrderItemLogger =
        Substitute.For<ILogger<CancelOrderItemHandler>>();
    private readonly ILogger<SellerCancelOrderItemHandler> _sellerCancelOrderItemLogger =
        Substitute.For<ILogger<SellerCancelOrderItemHandler>>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IOrderRealtimeNotifier>();
        _writer = new OrderNotificationWriter(_dbContext, TimeProvider.System);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task CreateOrder_PersistsNotificationForEveryItemOfEachSeller()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User firstSeller = await OrderTestData.SeedSellerAsync(_dbContext, "first-seller@example.com");
        User secondSeller = await OrderTestData.SeedSellerAsync(_dbContext, "second-seller@example.com");
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product firstProduct = await OrderTestData.SeedProductAsync(_dbContext, firstSeller, category, "First");
        Product secondProduct = await OrderTestData.SeedProductAsync(_dbContext, secondSeller, category, "Second");

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext,
                                                      buyer.Id,
                                                      "Main",
                                                      isDefault: true,
                                                      (firstProduct, 1),
                                                      (secondProduct, 2));

        CreateOrderHandler sut = new(_dbContext,
                                     TimeProvider.System,
                                     _notifier,
                                     _createOrderLogger,
                                     _writer);

        CreateOrderRequest request = new(cart.Id,
                                         [firstProduct.Id, secondProduct.Id],
                                         OrderPaymentWay.WhenFormed,
                                         "Address");

        // Act
        int orderId = (await sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None)).OrderId;

        // Assert
        Order order = await GetOrderAsync(orderId);
        List<OrderNotification> notifications = await GetNotificationsAsync();

        Dictionary<int, int> sellerByOrderItemId = order.Items.ToDictionary(item => item.Id,
                                                                            item => item.ProductId == firstProduct.Id
                                                                                ? firstSeller.Id
                                                                                : secondSeller.Id);

        Assert.Multiple(() =>
        {
            Assert.That(notifications, Has.Count.EqualTo(2));
            Assert.That(notifications.Select(notification => notification.Type),
                        Is.All.EqualTo(OrderNotificationType.OrderItemsCreated));
            Assert.That(notifications.Select(notification => notification.OrderId),
                        Is.All.EqualTo(orderId));
            Assert.That(notifications.Select(notification => notification.RecipientId),
                        Is.EquivalentTo(new[] { firstSeller.Id, secondSeller.Id }));
            Assert.That(notifications.Select(notification => notification.OrderItemId),
                        Is.EquivalentTo(order.Items.Select(item => item.Id)));
            Assert.That(notifications.All(notification =>
                                              sellerByOrderItemId[notification.OrderItemId] == notification.RecipientId),
                        Is.True);
            Assert.That(notifications.Select(notification => notification.ReadAt), Is.All.Null);
        });
    }


    [Test]
    public async Task ConfirmOrderItem_PersistsSingleNotificationForBuyerOnReplay()
    {
        // Arrange
        (User buyer, User seller, Order order, OrderItem item) = await SeedOrderItemAsync(OrderStatus.Pending);

        ConfirmOrderItemHandler sut = new(_dbContext, _notifier, _confirmOrderItemLogger, _writer);

        // Act
        await sut.Handle(item.Id, seller.Id, CancellationToken.None);
        await sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        List<OrderNotification> notifications = await GetNotificationsAsync();
        OrderNotification notification = notifications.Single();

        Assert.Multiple(() =>
        {
            Assert.That(notification.RecipientId, Is.EqualTo(buyer.Id));
            Assert.That(notification.Type, Is.EqualTo(OrderNotificationType.OrderItemConfirmed));
            Assert.That(notification.OrderId, Is.EqualTo(order.Id));
            Assert.That(notification.OrderItemId, Is.EqualTo(item.Id));
            Assert.That(notification.ReadAt, Is.Null);
        });
    }


    [Test]
    public async Task CancelOrderItem_PersistsNotificationsForBuyerAndSellerOnReplay()
    {
        // Arrange
        (User buyer, User seller, Order order, OrderItem item) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        CancelOrderItemHandler sut = CreateCancelOrderItemHandler();

        // Act
        await sut.Handle(item.Id, buyer.Id, CancellationToken.None);
        await sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        List<OrderNotification> notifications = await GetNotificationsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(notifications, Has.Count.EqualTo(2));
            Assert.That(notifications.Select(notification => notification.Type),
                        Is.All.EqualTo(OrderNotificationType.OrderItemCancelled));
            Assert.That(notifications.Select(notification => notification.OrderId),
                        Is.All.EqualTo(order.Id));
            Assert.That(notifications.Select(notification => notification.OrderItemId),
                        Is.All.EqualTo(item.Id));
            Assert.That(notifications.Select(notification => notification.RecipientId),
                        Is.EquivalentTo(new[] { buyer.Id, seller.Id }));
        });
    }


    [Test]
    public async Task CancelOrderItem_WhenProductIsMissing_PersistsOnlyBuyerNotification()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(null, "Deleted product", 10m, 2, OrderStatus.Pending));

        OrderItem item = order.Items.Single();

        CancelOrderItemHandler sut = CreateCancelOrderItemHandler();

        // Act
        await sut.Handle(item.Id, buyer.Id, CancellationToken.None);

        // Assert
        List<OrderNotification> notifications = await GetNotificationsAsync();
        OrderNotification notification = notifications.Single();

        Assert.Multiple(() =>
        {
            Assert.That(notification.RecipientId, Is.EqualTo(buyer.Id));
            Assert.That(notification.Type, Is.EqualTo(OrderNotificationType.OrderItemCancelled));
            Assert.That(notification.OrderId, Is.EqualTo(order.Id));
            Assert.That(notification.OrderItemId, Is.EqualTo(item.Id));
        });
    }


    [Test]
    public async Task SellerCancelOrderItem_PersistsNotificationsForBuyerAndSeller()
    {
        // Arrange
        (User buyer, User seller, Order order, OrderItem item) =
            await SeedOrderItemAsync(OrderStatus.Pending, stock: 7, quantity: 3);

        SellerCancelOrderItemHandler sut = new(_dbContext,
                                               new OrderItemCancellationService(_dbContext,
                                                                                _cancellationServiceLogger,
                                                                                _writer),
                                               _notifier,
                                               _sellerCancelOrderItemLogger);

        // Act
        await sut.Handle(item.Id, seller.Id, CancellationToken.None);

        // Assert
        List<OrderNotification> notifications = await GetNotificationsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(notifications, Has.Count.EqualTo(2));
            Assert.That(notifications.Select(notification => notification.Type),
                        Is.All.EqualTo(OrderNotificationType.OrderItemCancelled));
            Assert.That(notifications.Select(notification => notification.OrderId),
                        Is.All.EqualTo(order.Id));
            Assert.That(notifications.Select(notification => notification.OrderItemId),
                        Is.All.EqualTo(item.Id));
            Assert.That(notifications.Select(notification => notification.RecipientId),
                        Is.EquivalentTo(new[] { buyer.Id, seller.Id }));
        });
    }


    private CancelOrderItemHandler CreateCancelOrderItemHandler()
    {
        return new CancelOrderItemHandler(_dbContext,
                                          new OrderItemCancellationService(_dbContext,
                                                                           _cancellationServiceLogger,
                                                                           _writer),
                                          _notifier,
                                          _cancelOrderItemLogger);
    }


    private async Task<(User Buyer, User Seller, Order Order, OrderItem Item)>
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

        return (buyer, seller, order, order.Items.Single());
    }


    private async Task<Order> GetOrderAsync(int orderId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Orders
                              .AsNoTracking()
                              .Include(order => order.Items)
                              .SingleAsync(order => order.Id == orderId);
    }


    private async Task<List<OrderNotification>> GetNotificationsAsync()
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.OrderNotifications
                              .AsNoTracking()
                              .OrderBy(notification => notification.Id)
                              .ToListAsync();
    }
}
