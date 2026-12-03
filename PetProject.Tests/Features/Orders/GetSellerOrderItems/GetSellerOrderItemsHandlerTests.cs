using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Orders.GetSellerOrderItems;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Orders.GetSellerOrderItems;

[TestFixture]
[Category("Integration")]
public sealed class GetSellerOrderItemsHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetSellerOrderItemsHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetSellerOrderItemsHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenCursorIsNull_ReturnsNewestItemsAndNextCursor()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        (User seller, Product product) = await SeedSellerAndProductAsync();

        DateTimeOffset now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

        Order sameDateOrder = await OrderTestData.SeedOrderAsync(_dbContext,
                                                                 buyer.Id,
                                                                 now,
                                                                 OrderTestData.Item(product, 1),
                                                                 OrderTestData.Item(product, 2));

        Order olderOrder = await OrderTestData.SeedOrderAsync(_dbContext,
                                                              buyer.Id,
                                                              now.AddHours(-1),
                                                              OrderTestData.Item(product, 1));

        OrderItem[] sameDateItems = sameDateOrder.Items.OrderBy(item => item.Id).ToArray();
        OrderItem higherId = sameDateItems[^1];
        OrderItem lowerId = sameDateItems[0];
        OrderItem oldest = olderOrder.Items.Single();

        // Act
        CursorPage<SellerOrderItemResponse> first =
            await _sut.Handle(seller.Id, new GetSellerOrderItemsRequest(Limit: 1), CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.Items.Select(item => item.OrderItemId), Is.EqualTo(new[] { higherId.Id }));
            Assert.That(first.HasMore, Is.True);
            Assert.That(first.NextCursor, Is.Not.Null);
        });

        // Act
        CursorPage<SellerOrderItemResponse> second =
            await _sut.Handle(seller.Id,
                              new GetSellerOrderItemsRequest(Cursor: first.NextCursor, Limit: 1),
                              CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(item => item.OrderItemId), Is.EqualTo(new[] { lowerId.Id }));
            Assert.That(second.HasMore, Is.True);
            Assert.That(second.NextCursor, Is.Not.Null);
        });

        // Act
        CursorPage<SellerOrderItemResponse> third =
            await _sut.Handle(seller.Id,
                              new GetSellerOrderItemsRequest(Cursor: second.NextCursor, Limit: 1),
                              CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(third.Items.Select(item => item.OrderItemId), Is.EqualTo(new[] { oldest.Id }));
            Assert.That(third.HasMore, Is.False);
            Assert.That(third.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenStatusFilterIsSet_ReturnsOnlyMatchingItemsAcrossPages()
    {
        // Arrange
        User buyer = await OrderTestData.SeedBuyerAsync(_dbContext);
        (User seller, Product product) = await SeedSellerAndProductAsync();

        DateTimeOffset now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

        Order newestPending = await OrderTestData.SeedOrderAsync(_dbContext,
                                                                 buyer.Id,
                                                                 now,
                                                                 OrderTestData.Item(product, 1, OrderStatus.Pending));

        await OrderTestData.SeedOrderAsync(_dbContext,
                                           buyer.Id,
                                           now.AddHours(-1),
                                           OrderTestData.Item(product, 1, OrderStatus.Confirmed));

        Order oldestPending = await OrderTestData.SeedOrderAsync(_dbContext,
                                                                 buyer.Id,
                                                                 now.AddHours(-2),
                                                                 OrderTestData.Item(product, 1, OrderStatus.Pending));

        // Act
        CursorPage<SellerOrderItemResponse> first =
            await _sut.Handle(seller.Id,
                              new GetSellerOrderItemsRequest(Status: OrderStatus.Pending, Limit: 1),
                              CancellationToken.None);

        CursorPage<SellerOrderItemResponse> second =
            await _sut.Handle(seller.Id,
                              new GetSellerOrderItemsRequest(Status: OrderStatus.Pending,
                                                             Cursor: first.NextCursor,
                                                             Limit: 1),
                              CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.Items.Select(item => item.OrderItemId),
                        Is.EqualTo(new[] { newestPending.Items.Single().Id }));
            Assert.That(first.HasMore, Is.True);
            Assert.That(second.Items.Select(item => item.OrderItemId),
                        Is.EqualTo(new[] { oldestPending.Items.Single().Id }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSellerHasNoItems_ReturnsEmptyPage()
    {
        // Arrange
        (User seller, _) = await SeedSellerAndProductAsync();

        // Act
        CursorPage<SellerOrderItemResponse> page =
            await _sut.Handle(seller.Id, new GetSellerOrderItemsRequest(), CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(page.Items, Is.Empty);
            Assert.That(page.HasMore, Is.False);
            Assert.That(page.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenCursorIsMalformed_ThrowsInvalidCursorException()
    {
        // Arrange
        (User seller, _) = await SeedSellerAndProductAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCursorException>(() =>
                                                                 _sut.Handle(seller.Id,
                                                                             new GetSellerOrderItemsRequest(Cursor: "not a valid cursor!%%"),
                                                                             CancellationToken.None));
    }


    private async Task<(User Seller, Product Product)> SeedSellerAndProductAsync()
    {
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);
        Product product = await OrderTestData.SeedProductAsync(_dbContext, seller, category);

        return (seller, product);
    }
}
