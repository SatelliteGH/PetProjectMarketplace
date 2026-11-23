using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.GetOrder;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.GetOrder;

[TestFixture]
[Category("Integration")]
public sealed class GetOrderHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetOrderHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetOrderHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenOrderBelongsToBuyer_ReturnsOrderWithItems()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        (_, Product product) = await SeedSellerAndProductAsync();

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         OrderTestData.Item(product, 2));

        // Act
        OrderResponse response = await _sut.Handle(order.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.Id, Is.EqualTo(order.Id));
            Assert.That(response.DeliveryAddress, Is.EqualTo("Test address 1"));
            Assert.That(response.TotalPrice, Is.EqualTo(product.Price * 2));
            Assert.That(response.Items, Has.Count.EqualTo(1));
        });

        Assert.Multiple(() =>
        {
            Assert.That(response.Items.Single().ProductName, Is.EqualTo(product.Name));
            Assert.That(response.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(response.Items.Single().Status, Is.EqualTo(OrderStatus.Pending));
        });
    }


    [Test]
    public async Task Handle_WhenOrderBelongsToAnotherBuyer_ThrowsOrderNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User stranger = await OrderTestData.SeedBuyerAsync(_dbContext, "stranger@example.com");
        (_, Product product) = await SeedSellerAndProductAsync();

        Order order = await OrderTestData.SeedOrderAsync(_dbContext,
                                                         buyer.Id,
                                                         OrderTestData.Item(product, 1));

        // Act & Assert
        await Assert.ThrowsAsync<OrderNotFoundException>(() => _sut.Handle(order.Id, stranger.Id, CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenOrderDoesNotExist_ThrowsOrderNotFoundException()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);

        // Act & Assert
        await Assert.ThrowsAsync<OrderNotFoundException>(() => _sut.Handle(999, buyer.Id, CancellationToken.None));
    }


    private async Task<(User Seller, Product Product)> SeedSellerAndProductAsync()
    {
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        return (seller, product);
    }
}