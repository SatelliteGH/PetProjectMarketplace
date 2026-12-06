using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Products.GetProducts;

[TestFixture]
[Category("Integration")]
public sealed class GetProductsHandlerPaginationTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetProductsHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetProductsHandler(new ProductCatalogQuery(_dbContext));
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenSortedByNameAscending_PaginatesWithIdTieBreakerOnPostgres()
    {
        // Arrange
        (User seller, Category category) = await SeedCatalogAsync();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product alpha = CreateProduct("alpha", 10m, publishedAt, seller, category);
        Product beta = CreateProduct("beta", 20m, publishedAt, seller, category);
        Product betaTie = CreateProduct("beta", 30m, publishedAt, seller, category);
        Product gamma = CreateProduct("gamma", 40m, publishedAt, seller, category);

        _dbContext.Products.AddRange(alpha, beta, betaTie, gamma);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Name,
                                                                                     SortDirection: SortDirection.Asc,
                                                                                     Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Id), Is.EqualTo(new[] { alpha.Id, beta.Id }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Name,
                                                                                     SortDirection: SortDirection.Asc,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Id), Is.EqualTo(new[] { betaTie.Id, gamma.Id }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSortedByPriceDescending_PaginatesWithIdTieBreakerOnPostgres()
    {
        // Arrange
        (User seller, Category category) = await SeedCatalogAsync();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product cheap = CreateProduct("cheap", 10m, publishedAt, seller, category);
        Product middle = CreateProduct("middle", 20m, publishedAt, seller, category);
        Product middleTie = CreateProduct("middleTie", 20m, publishedAt, seller, category);
        Product expensive = CreateProduct("expensive", 30m, publishedAt, seller, category);

        _dbContext.Products.AddRange(cheap, middle, middleTie, expensive);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Id), Is.EqualTo(new[] { expensive.Id, middleTie.Id }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Id), Is.EqualTo(new[] { middle.Id, cheap.Id }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSortedByPublishedAtDescending_PaginatesAndPutsNullLastOnPostgres()
    {
        // Arrange
        (User seller, Category category) = await SeedCatalogAsync();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product newest = CreateProduct("newest", 10m, now, seller, category);
        Product older = CreateProduct("older", 20m, now.AddHours(-1), seller, category);
        Product olderTie = CreateProduct("olderTie", 30m, now.AddHours(-1), seller, category);
        Product oldest = CreateProduct("oldest", 40m, now.AddHours(-2), seller, category);
        Product withoutPublishedAt = CreateProduct("withoutPublishedAt", 50m, null, seller, category);

        _dbContext.Products.AddRange(newest, older, olderTie, oldest, withoutPublishedAt);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Id), Is.EqualTo(new[] { newest.Id, olderTie.Id }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.That(second.Items.Select(product => product.Id), Is.EqualTo(new[] { older.Id, oldest.Id }));

        // Act
        CursorPage<ProductResponse> third = await _sut.Handle(new GetProductsRequest(Cursor: second.NextCursor,
                                                                                    Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(third.Items.Select(product => product.Id), Is.EqualTo(new[] { withoutPublishedAt.Id }));
            Assert.That(third.HasMore, Is.False);
            Assert.That(third.NextCursor, Is.Null);
        });
    }


    private async Task<(User Seller, Category Category)> SeedCatalogAsync()
    {
        User seller = await OrderTestData.SeedSellerAsync(_dbContext);
        Category category = await OrderTestData.SeedCategoryAsync(_dbContext);

        return (seller, category);
    }


    private static Product CreateProduct(string name,
                                         decimal price,
                                         DateTimeOffset? publishedAt,
                                         User seller,
                                         Category category)
    {
        return new Product
        {
            Name = name,
            Description = name,
            Price = price,
            IsPublished = true,
            PublishedAt = publishedAt,
            SellerProfileId = seller.Id,
            CategoryId = category.Id
        };
    }
}
