using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Products.GetProducts;

[TestFixture]
public sealed class GetProductsPaginationTests
{
    private AppDbContext _dbContext = null!;
    private GetProductsHandler _sut = null!;


    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _sut = new GetProductsHandler(new ProductCatalogQuery(_dbContext));
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenSortedByPublishedAtDescending_ReturnsNewestFirstWithIdTieBreaker()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product oldest = CreateProduct("Oldest", 10m, now.AddHours(-2), category, seller);
        Product newer = CreateProduct("Newer", 20m, now.AddHours(-1), category, seller);
        Product newerTie = CreateProduct("NewerTie", 30m, now.AddHours(-1), category, seller);
        Product newest = CreateProduct("Newest", 40m, now, category, seller);

        _dbContext.Products.AddRange(oldest, newer, newerTie, newest);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "Newest", "NewerTie" }));
            Assert.That(first.Items[0].PublishedAt, Is.EqualTo(now));
            Assert.That(first.HasMore, Is.True);
            Assert.That(first.NextCursor, Is.Not.Null);
        });

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "Newer", "Oldest" }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSortedByPublishedAtAscending_ReturnsOldestFirst()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("Oldest", 10m, now.AddHours(-2), category, seller),
                                     CreateProduct("Newer", 20m, now.AddHours(-1), category, seller),
                                     CreateProduct("NewerTie", 30m, now.AddHours(-1), category, seller),
                                     CreateProduct("Newest", 40m, now, category, seller));

        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortDirection: SortDirection.Asc,
                                                                                     Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Name),
                    Is.EqualTo(new[] { "Oldest", "Newer" }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortDirection: SortDirection.Asc,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "NewerTie", "Newest" }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenPublishedAtIsNull_SortsItLastForDescending()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("Published", 10m, now, category, seller),
                                     CreateProduct("WithoutPublishedAt", 20m, null, category, seller));

        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(new GetProductsRequest());

        // Assert
        Assert.That(page.Items.Select(product => product.Name),
                    Is.EqualTo(new[] { "Published", "WithoutPublishedAt" }));
    }


    [Test]
    public async Task Handle_WhenCategoryFilterAndCursorAreSet_ReturnsOnlyFilteredProductsAcrossPages()
    {
        // Arrange
        (Category food, SellerProfile seller) = SeedCatalog();
        Category toys = new() { Name = "Toys" };
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("Food Newest", 10m, now, food, seller),
                                     CreateProduct("Toy", 20m, now.AddHours(-1), toys, seller),
                                     CreateProduct("Food Oldest", 30m, now.AddHours(-2), food, seller));

        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(CategoryId: food.Id,
                                                                                     Limit: 1));

        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(CategoryId: food.Id,
                                                                                      Cursor: first.NextCursor,
                                                                                      Limit: 1));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.Items.Select(product => product.Name), Is.EqualTo(new[] { "Food Newest" }));
            Assert.That(first.HasMore, Is.True);
            Assert.That(second.Items.Select(product => product.Name), Is.EqualTo(new[] { "Food Oldest" }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenCursorIsMalformed_ThrowsInvalidCursorException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<InvalidCursorException>(() =>
                                                         _sut.Handle(new GetProductsRequest(Cursor: "not a valid cursor!%%")));
    }


    [Test]
    public async Task Handle_WhenCursorSortDoesNotMatchRequest_ThrowsInvalidCursorException()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("First", 10m, now, category, seller),
                                     CreateProduct("Second", 20m, now.AddHours(-1), category, seller));

        await _dbContext.SaveChangesAsync();

        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(Limit: 1));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCursorException>(() =>
                                                         _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                            Cursor: first.NextCursor,
                                                                                            Limit: 1)));
    }


    [Test]
    public async Task Handle_WhenCursorDirectionDoesNotMatchRequest_ThrowsInvalidCursorException()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("First", 10m, now, category, seller),
                                     CreateProduct("Second", 20m, now.AddHours(-1), category, seller));

        await _dbContext.SaveChangesAsync();

        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(Limit: 1));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidCursorException>(() =>
                                                         _sut.Handle(new GetProductsRequest(SortDirection: SortDirection.Asc,
                                                                                            Cursor: first.NextCursor,
                                                                                            Limit: 1)));
    }


    [Test]
    public async Task Handle_WhenSortedByPriceDescending_ReturnsMostExpensiveFirstWithIdTieBreaker()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product cheap = CreateProduct("Cheap", 10m, publishedAt, category, seller);
        Product middle = CreateProduct("Middle", 20m, publishedAt, category, seller);
        Product middleTie = CreateProduct("MiddleTie", 20m, publishedAt, category, seller);
        Product expensive = CreateProduct("Expensive", 30m, publishedAt, category, seller);

        _dbContext.Products.AddRange(cheap, middle, middleTie, expensive);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "Expensive", "MiddleTie" }));
            Assert.That(first.HasMore, Is.True);
            Assert.That(first.NextCursor, Is.Not.Null);
        });

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "Middle", "Cheap" }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSortedByPriceAscending_ReturnsCheapestFirst()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        _dbContext.Products.AddRange(CreateProduct("Cheap", 10m, publishedAt, category, seller),
                                     CreateProduct("Middle", 20m, publishedAt, category, seller),
                                     CreateProduct("MiddleTie", 20m, publishedAt, category, seller),
                                     CreateProduct("Expensive", 30m, publishedAt, category, seller));

        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     SortDirection: SortDirection.Asc,
                                                                                     Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Name), Is.EqualTo(new[] { "Cheap", "Middle" }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Price,
                                                                                     SortDirection: SortDirection.Asc,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Name),
                        Is.EqualTo(new[] { "MiddleTie", "Expensive" }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenSortedByNameAscending_ReturnsAlphabeticalWithIdTieBreaker()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product alpha = CreateProduct("alpha", 10m, publishedAt, category, seller);
        Product beta = CreateProduct("beta", 20m, publishedAt, category, seller);
        Product betaTie = CreateProduct("beta", 30m, publishedAt, category, seller);
        Product gamma = CreateProduct("gamma", 40m, publishedAt, category, seller);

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
    public async Task Handle_WhenSortedByNameDescending_ReturnsReverseAlphabeticalWithIdTieBreaker()
    {
        // Arrange
        (Category category, SellerProfile seller) = SeedCatalog();
        DateTimeOffset publishedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

        Product alpha = CreateProduct("alpha", 10m, publishedAt, category, seller);
        Product beta = CreateProduct("beta", 20m, publishedAt, category, seller);
        Product betaTie = CreateProduct("beta", 30m, publishedAt, category, seller);
        Product gamma = CreateProduct("gamma", 40m, publishedAt, category, seller);

        _dbContext.Products.AddRange(alpha, beta, betaTie, gamma);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> first = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Name,
                                                                                     Limit: 2));

        // Assert
        Assert.That(first.Items.Select(product => product.Id), Is.EqualTo(new[] { gamma.Id, betaTie.Id }));

        // Act
        CursorPage<ProductResponse> second = await _sut.Handle(new GetProductsRequest(SortBy: ProductSortField.Name,
                                                                                     Cursor: first.NextCursor,
                                                                                     Limit: 2));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(second.Items.Select(product => product.Id), Is.EqualTo(new[] { beta.Id, alpha.Id }));
            Assert.That(second.HasMore, Is.False);
            Assert.That(second.NextCursor, Is.Null);
        });
    }


    private static (Category Category, SellerProfile Seller) SeedCatalog()
    {
        Category category = new() { Name = "Food" };
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
            }
        };

        return (category, seller);
    }


    private static Product CreateProduct(string name,
                                         decimal price,
                                         DateTimeOffset? publishedAt,
                                         Category category,
                                         SellerProfile seller)
    {
        return new Product
        {
            Name = name,
            Description = name,
            Price = price,
            IsPublished = true,
            PublishedAt = publishedAt,
            Category = category,
            SellerProfile = seller
        };
    }
}
