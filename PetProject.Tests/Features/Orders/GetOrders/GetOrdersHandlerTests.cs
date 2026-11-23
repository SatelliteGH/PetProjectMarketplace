using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.GetOrders;

[TestFixture]
[Category("Integration")]
public sealed class GetOrdersHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetOrdersHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetOrdersHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenBuyerHasOrders_ReturnsOnlyBuyerOrdersNewestFirst()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User otherBuyer = await OrderTestData.SeedBuyerAsync(_dbContext, "other@example.com");
        (_, Product product) = await SeedSellerAndProductAsync();

        DateTimeOffset now = DateTimeOffset.UtcNow;

        Order olderOrder = await OrderTestData.SeedOrderAsync(_dbContext,
                                                              buyer.Id,
                                                              now.AddHours(-2),
                                                              OrderTestData.Item(product, 1));

        Order newerOrder = await OrderTestData.SeedOrderAsync(_dbContext,
                                                              buyer.Id,
                                                              now.AddHours(-1),
                                                              OrderTestData.Item(product, 2));

        await OrderTestData.SeedOrderAsync(_dbContext,
                                           otherBuyer.Id,
                                           now,
                                           OrderTestData.Item(product, 5));

        // Act
        IReadOnlyList<OrderResponse> result = await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result.Select(order => order.Id), Is.EqualTo(new[] { newerOrder.Id, olderOrder.Id }));
    }


    [Test]
    public async Task Handle_WhenOrderHasItems_ReturnsSnapshotsAndTotal()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        (_, Product product) = await SeedSellerAndProductAsync(price: 100m);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         new OrderItemSeed(product.Id,
                                                                           "Snapshot name",
                                                                           40m,
                                                                           2,
                                                                           OrderStatus.Pending));

        // Act
        IReadOnlyList<OrderResponse> result = await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        OrderResponse response = result.Single();

        Assert.Multiple(() =>
        {
            Assert.That(response.Id, Is.EqualTo(order.Id));
            Assert.That(response.DeliveryAddress, Is.EqualTo("Test address 1"));
            Assert.That(response.PaymentWay, Is.EqualTo(OrderPaymentWay.WhenFormed));
            Assert.That(response.TotalPrice, Is.EqualTo(80m));
            Assert.That(response.Items, Has.Count.EqualTo(1));
        });

        OrderItemResponse item = response.Items.Single();

        Assert.Multiple(() =>
        {
            Assert.That(item.ProductId, Is.EqualTo(product.Id));
            Assert.That(item.ProductName, Is.EqualTo("Snapshot name"));
            Assert.That(item.UnitPrice, Is.EqualTo(40m));
            Assert.That(item.Quantity, Is.EqualTo(2));
            Assert.That(item.TotalPrice, Is.EqualTo(80m));
            Assert.That(item.Status, Is.EqualTo(OrderStatus.Pending));
        });
    }


    [Test]
    public async Task Handle_WhenBuyerHasNoOrders_ReturnsEmptyList()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);

        // Act
        IReadOnlyList<OrderResponse> result = await _sut.Handle(buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result, Is.Empty);
    }


    private async Task<(User Seller, Product Product)> SeedSellerAndProductAsync(decimal price = 10m)
    {
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, price: price);

        return (seller, product);
    }
}