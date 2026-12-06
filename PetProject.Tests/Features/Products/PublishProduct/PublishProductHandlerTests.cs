using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Products.PublishProduct;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Products.PublishProduct;

[TestFixture]
public sealed class PublishProductHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private AppDbContext _dbContext = null!;
    private PublishProductHandler _sut = null!;


    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _sut = new PublishProductHandler(_dbContext,
                                         new FixedTimeProvider(Now),
                                         NullLogger<PublishProductHandler>.Instance);
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenProductIsUnpublished_SetsPublishedAt()
    {
        // Arrange
        (SellerProfile seller, Product product) = await SeedProductAsync();

        // Act
        await _sut.Handle(product.Id, seller.UserId, CancellationToken.None);

        // Assert
        Product updated = await _dbContext.Products.SingleAsync(item => item.Id == product.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updated.IsPublished, Is.True);
            Assert.That(updated.PublishedAt, Is.EqualTo(Now));
        });
    }


    [Test]
    public async Task Handle_WhenProductIsRepublished_UpdatesPublishedAt()
    {
        // Arrange
        DateTimeOffset previousPublishedAt = Now.AddDays(-1);
        (SellerProfile seller, Product product) = await SeedProductAsync(true, previousPublishedAt);

        DateTimeOffset republishedAt = Now.AddDays(1);
        PublishProductHandler sut = new(_dbContext,
                                        new FixedTimeProvider(republishedAt),
                                        NullLogger<PublishProductHandler>.Instance);

        // Act
        await sut.Handle(product.Id, seller.UserId, CancellationToken.None);

        // Assert
        Product updated = await _dbContext.Products.SingleAsync(item => item.Id == product.Id);
        Assert.That(updated.PublishedAt, Is.EqualTo(republishedAt));
    }


    private async Task<(SellerProfile Seller, Product Product)> SeedProductAsync(bool isPublished = false,
                                                                                 DateTimeOffset? publishedAt = null)
    {
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
            }
        };

        Category category = new() { Name = "Food" };

        Product product = new()
        {
            Name = "Cat Food",
            Description = "Dry food",
            Price = 10m,
            IsPublished = isPublished,
            PublishedAt = publishedAt,
            Category = category,
            SellerProfile = seller
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync();

        return (seller, product);
    }


    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
