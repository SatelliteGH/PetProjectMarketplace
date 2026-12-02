using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.CreateOrder;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Realtime;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.CreateOrder;

[TestFixture]
[Category("Integration")]
public sealed class CreateOrderHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private CreateOrderHandler _sut = null!;
    private IOrderRealtimeNotifier _notifier = null!;
    private readonly ILogger<CreateOrderHandler> _logger = Substitute.For<ILogger<CreateOrderHandler>>();
    private readonly IOrderNotificationWriter _orderNotificationWriter =
        Substitute.For<IOrderNotificationWriter>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _notifier = Substitute.For<IOrderRealtimeNotifier>();
        _sut = new CreateOrderHandler(_dbContext, TimeProvider.System, _notifier, _logger, _orderNotificationWriter);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenCartIsValid_CreatesOrderWithSnapshotsAndReservesStock()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext,
                                                               seller,
                                                               category,
                                                               "Keyboard",
                                                               price: 25.50m,
                                                               stock: 10);

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "Main", isDefault: true, (product, 3));

        CreateOrderRequest request = new(cart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Main street 1");

        // Act
        int orderId = (await _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None)).OrderId;

        // Assert
        Order order = await GetOrderAsync(orderId);

        Assert.Multiple(() =>
        {
            Assert.That(order.BuyerId, Is.EqualTo(buyer.Id));
            Assert.That(order.DeliveryAddress, Is.EqualTo("Main street 1"));
            Assert.That(order.PaymentWay, Is.EqualTo(OrderPaymentWay.WhenFormed));
            Assert.That(order.Items, Has.Count.EqualTo(1));
        });

        OrderItem orderItem = order.Items.Single();

        Assert.Multiple(() =>
        {
            Assert.That(orderItem.ProductId, Is.EqualTo(product.Id));
            Assert.That(orderItem.ProductName, Is.EqualTo("Keyboard"));
            Assert.That(orderItem.UnitPrice, Is.EqualTo(25.50m));
            Assert.That(orderItem.Quantity, Is.EqualTo(3));
            Assert.That(orderItem.Status, Is.EqualTo(OrderStatus.Pending));
        });

        Assert.That(await GetStockAsync(product.Id), Is.EqualTo(7));
        Assert.That(await GetCartItemCountAsync(cart.Id), Is.Zero);

        await _notifier.Received(1)
                       .NotifySellersAsync(orderId,
                                           Arg.Is<IReadOnlyDictionary<int, int[]>>(map => map.Count == 1 &&
                                                                                          ContainsSingleItem(map, seller.Id, orderItem.Id)),
                                           Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenIdempotencyKeyIsRepeated_ReturnsSameOrderWithoutReservingStockAgain()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, stock: 10);
        Cart cart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "Main", isDefault: true, (product, 3));

        CreateOrderRequest request = new(cart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Address");

        // Act
        CreateOrderResult first = await _sut.Handle(buyer.Id, request, "checkout-1", CancellationToken.None);
        CreateOrderResult second = await _sut.Handle(buyer.Id, request, "checkout-1", CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsNew, Is.True);
            Assert.That(second.IsNew, Is.False);
            Assert.That(second.OrderId, Is.EqualTo(first.OrderId));
        });

        Assert.That(await CountOrdersAsync(), Is.EqualTo(1));
        Assert.That(await GetStockAsync(product.Id), Is.EqualTo(7));

        await _notifier.Received(1)
                       .NotifySellersAsync(first.OrderId,
                                           Arg.Any<IReadOnlyDictionary<int, int[]>>(),
                                           Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenCartBelongsToAnotherBuyer_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User otherBuyer = await OrderTestData.SeedBuyerAsync(_dbContext, "other@example.com");
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        Cart otherBuyerCart = await OrderTestData.SeedCartAsync(_dbContext,
                                                                otherBuyer.Id,
                                                                "Other",
                                                                isDefault: true,
                                                                (product, 1));

        CreateOrderRequest request = new(otherBuyerCart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Address");

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() => _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None));

        Assert.That(await CountOrdersAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenAnotherBuyerUsesSameKey_CreatesSeparateOrder()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User otherBuyer = await OrderTestData.SeedBuyerAsync(_dbContext, "other@example.com");
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        Cart buyerCart = await OrderTestData.SeedCartAsync(_dbContext,
                                                           buyer.Id,
                                                           "Other",
                                                           isDefault: true,
                                                           (product, 3));

        Cart otherBuyerCart = await OrderTestData.SeedCartAsync(_dbContext,
                                                                otherBuyer.Id,
                                                                "Other",
                                                                isDefault: true,
                                                                (product, 3));


        CreateOrderRequest buyerRequest = new(buyerCart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Address");
        CreateOrderRequest otherBuyerRequest = new(otherBuyerCart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Address");
        const string idempotencyKey = "checkout-1";

        // Act
        CreateOrderResult first = await _sut.Handle(buyer.Id, buyerRequest, idempotencyKey, CancellationToken.None);
        CreateOrderResult second = await _sut.Handle(otherBuyer.Id, otherBuyerRequest, idempotencyKey, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsNew, Is.True);
            Assert.That(second.IsNew, Is.True);
            Assert.That(first.OrderId, Is.Not.EqualTo(second.OrderId));
        });

        Assert.That(await CountOrdersAsync(), Is.EqualTo(2));
        Assert.That(await GetStockAsync(product.Id), Is.EqualTo(4));
    }


    [Test]
    public async Task Handle_WhenSameKeyIsSubmittedConcurrently_ReturnsSingleOrderAndReservesStockOnce()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product firstProduct = await OrderTestData.SeedProductAsync(_dbContext, seller, category, "First", stock: 10);
        Product secondProduct = await OrderTestData.SeedProductAsync(_dbContext, seller, category, "Second", stock: 10);

        Cart firstCart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "First", isDefault: true, (firstProduct, 1));
        Cart secondCart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "Second", isDefault: false, (secondProduct, 1));

        await using AppDbContext firstContext = _database.CreateContext();
        await using AppDbContext secondContext = _database.CreateContext();

        AsyncBarrier barrier = new(participantCount: 2);

        // The barrier sits in GetUtcNow: both handlers already passed the early idempotency
        // lookup and reserved stock, but neither has inserted the order yet.
        CreateOrderHandler firstHandler = new(firstContext, new BarrierTimeProvider(barrier), _notifier, _logger, _orderNotificationWriter);
        CreateOrderHandler secondHandler = new(secondContext, new BarrierTimeProvider(barrier), _notifier, _logger, _orderNotificationWriter);

        CreateOrderRequest firstRequest = new(firstCart.Id, [firstProduct.Id], OrderPaymentWay.WhenFormed, "Address");
        CreateOrderRequest secondRequest = new(secondCart.Id, [secondProduct.Id], OrderPaymentWay.WhenFormed, "Address");

        // Act
        CreateOrderResult[] results = await Task.WhenAll(
                                                         firstHandler.Handle(buyer.Id, firstRequest, "checkout-1", CancellationToken.None),
                                                         secondHandler.Handle(buyer.Id, secondRequest, "checkout-1", CancellationToken.None));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(results.Count(result => result.IsNew), Is.EqualTo(1));
            Assert.That(results.Select(result => result.OrderId).Distinct(), Has.Exactly(1).Items);
        });

        int orders = await CountOrdersAsync();
        int stock = await GetStockAsync(firstProduct.Id) + await GetStockAsync(secondProduct.Id);
        int cartItems = await GetCartItemCountAsync(firstCart.Id) + await GetCartItemCountAsync(secondCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(orders, Is.EqualTo(1));
            Assert.That(stock, Is.EqualTo(19));
            Assert.That(cartItems, Is.EqualTo(1));
        });

        await _notifier.Received(1)
                       .NotifySellersAsync(results[0].OrderId,
                                           Arg.Any<IReadOnlyDictionary<int, int[]>>(),
                                           Arg.Any<CancellationToken>());
    }


    [Test]
    public async Task Handle_WhenRequestedProductIsNotInCart_ThrowsCartItemNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product productInCart = await OrderTestData.SeedProductAsync(_dbContext, seller, category, "In cart");
        Product productNotInCart = await OrderTestData.SeedProductAsync(_dbContext, seller, category, "Not in cart");

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext,
                                                      buyer.Id,
                                                      "Main",
                                                      isDefault: true,
                                                      (productInCart, 1));

        CreateOrderRequest request = new(cart.Id,
                                         [productInCart.Id, productNotInCart.Id],
                                         OrderPaymentWay.WhenFormed,
                                         "Address");

        // Act & Assert
        await Assert.ThrowsAsync<CartItemNotFoundException>(() => _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None));

        Assert.That(await GetStockAsync(productInCart.Id), Is.EqualTo(10));
        Assert.That(await CountOrdersAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenProductIsNotVisible_ThrowsProductNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product deletedProduct = await OrderTestData.SeedProductAsync(_dbContext,
                                                                      seller,
                                                                      category,
                                                                      isDeleted: true);

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext,
                                                      buyer.Id,
                                                      "Main",
                                                      isDefault: true,
                                                      (deletedProduct, 1));

        CreateOrderRequest request = new(cart.Id, [deletedProduct.Id], OrderPaymentWay.WhenFormed, "Address");

        // Act & Assert
        await Assert.ThrowsAsync<ProductNotFoundException>(() => _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None));

        Assert.That(await GetStockAsync(deletedProduct.Id), Is.EqualTo(10));
        Assert.That(await CountOrdersAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenStockIsInsufficient_ThrowsProductInsufficientStockExceptionAndKeepsStock()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, stock: 1);

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "Main", isDefault: true, (product, 3));

        CreateOrderRequest request = new(cart.Id, [product.Id], OrderPaymentWay.WhenFormed, "Address");

        // Act & Assert
        await Assert.ThrowsAsync<ProductInsufficientStockException>(() => _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None));

        Assert.That(await GetStockAsync(product.Id), Is.EqualTo(1));
        Assert.That(await CountOrdersAsync(), Is.Zero);
    }


    [Test]
    public async Task Handle_WhenSellerNotificationFails_StillCreatesOrder()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        Cart cart = await OrderTestData.SeedCartAsync(_dbContext, buyer.Id, "Main", isDefault: true, (product, 1));

        _notifier.NotifySellersAsync(Arg.Any<int>(),
                                     Arg.Any<IReadOnlyDictionary<int, int[]>>(),
                                     Arg.Any<CancellationToken>())
                 .Returns(Task.FromException(new InvalidOperationException("SignalR is unavailable")));

        CreateOrderRequest request = new(cart.Id, [product.Id], OrderPaymentWay.WhenOrderDelivered, "Address");

        // Act
        int orderId = (await _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None)).OrderId;

        // Assert
        Order order = await GetOrderAsync(orderId);

        Assert.Multiple(() =>
        {
            Assert.That(order.Items, Has.Count.EqualTo(1));
            Assert.That(order.PaymentWay, Is.EqualTo(OrderPaymentWay.WhenOrderDelivered));
        });
    }


    [Test]
    public async Task Handle_WhenCartContainsItemsFromSeveralSellers_NotifiesEachSeller()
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

        CreateOrderRequest request = new(cart.Id,
                                         [firstProduct.Id, secondProduct.Id],
                                         OrderPaymentWay.WhenFormed,
                                         "Address");

        // Act
        int orderId = (await _sut.Handle(buyer.Id, request, idempotencyKey: null, CancellationToken.None)).OrderId;

        // Assert
        await _notifier.Received(1)
                       .NotifySellersAsync(orderId,
                                           Arg.Is<IReadOnlyDictionary<int, int[]>>(map =>
                                                                                       map.Count == 2 &&
                                                                                       ContainsSingleItem(map, firstSeller.Id) &&
                                                                                       ContainsSingleItem(map, secondSeller.Id)),
                                           Arg.Any<CancellationToken>());
    }


    private async Task<Order> GetOrderAsync(int orderId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Orders
                              .AsNoTracking()
                              .Include(order => order.Items)
                              .SingleAsync(order => order.Id == orderId);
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


    private async Task<int> GetCartItemCountAsync(int cartId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.CartItems.CountAsync(item => item.CartId == cartId);
    }


    private async Task<int> CountOrdersAsync()
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Orders.CountAsync();
    }


    private static bool ContainsSingleItem(IReadOnlyDictionary<int, int[]> map, int sellerId)
    {
        return map.TryGetValue(sellerId, out int[]? ids) && ids.Length == 1;
    }


    private static bool ContainsSingleItem(IReadOnlyDictionary<int, int[]> map, int sellerId, int orderItemId)
    {
        return map.TryGetValue(sellerId, out int[]? ids) && ids.Length == 1 && ids[0] == orderItemId;
    }


    private sealed class BarrierTimeProvider(AsyncBarrier barrier) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            barrier.SignalAndWaitAsync(CancellationToken.None).GetAwaiter().GetResult();

            return DateTimeOffset.UtcNow;
        }
    }
}