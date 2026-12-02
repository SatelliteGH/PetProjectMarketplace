using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.Notifications;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.Services;

[TestFixture]
[Category("Integration")]
public sealed class OrderItemCancellationServiceTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private readonly ILogger<OrderItemCancellationService> _logger =
        Substitute.For<ILogger<OrderItemCancellationService>>();
    private readonly IOrderNotificationWriter _orderNotificationWriter =
        Substitute.For<IOrderNotificationWriter>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task CancelAsync_WhenSnapshotIsStale_ReleasesStockOnce()
    {
        // Arrange
        (Order order, OrderItem item, Product product) = await SeedPendingOrderItemAsync(stock: 7, quantity: 3);

        CancelableOrderItem staleSnapshot = new(item.Id, order.Id, OrderStatus.Pending, product.Id, item.Quantity, order.BuyerId);
        OrderItemCancellationService sut = new(_dbContext, _logger, _orderNotificationWriter);

        // Act
        OrderStatus first = await sut.CancelAsync(staleSnapshot, CancellationToken.None);
        OrderStatus second = await sut.CancelAsync(staleSnapshot, CancellationToken.None);

        // Assert
        OrderStatus status = await GetStatusAsync(item.Id);
        int stock = await GetStockAsync(product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(second, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(status, Is.EqualTo(OrderStatus.Cancelled));
            Assert.That(stock, Is.EqualTo(10));
        });
    }


    private async Task<(Order Order, OrderItem Item, Product Product)> SeedPendingOrderItemAsync(int stock, int quantity)
    {
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category, stock: stock);

        Order order = await OrderTestData.SeedOrderAsync(_dbContext, buyer.Id, OrderTestData.Item(product, quantity));

        return (order, order.Items.Single(), product);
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
