using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Products.CreateProduct;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Products.CreateProduct;

[TestFixture]
public sealed class CreateProductHandlerTests
{
    private AppDbContext _dbContext = null!;
    private CreateProductHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new AppDbContext(options);
        _handler = new CreateProductHandler(_dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task Handle_WhenRequestIsValid_SavesProductAndReturnsId()
    {
        // Arrange
        Category category = new()
        {
            Name = "Electronics"
        };

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync();

        CreateProductRequest request = CreateValidRequest(categoryId: category.Id);

        // Act
        int productId = await _handler.Handle(request);

        // Assert
        Product? product = await _dbContext.Products.SingleOrDefaultAsync(product => product.Id == productId);

        Assert.That(productId, Is.GreaterThan(0));
        Assert.That(product, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(product!.Name, Is.EqualTo("Gaming Mouse"));
            Assert.That(product.Description, Is.EqualTo("Wireless gaming mouse"));
            Assert.That(product.Price, Is.EqualTo(99.99m));
            Assert.That(product.CategoryId, Is.EqualTo(category.Id));
            Assert.That(product.SellerProfileId, Is.EqualTo(1));
            Assert.That(product.IsPublished, Is.False);
        });
    }

    [Test]
    public async Task Handle_WhenCategoryDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(categoryId: 999);

        // Act
        InvalidOperationException? exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(request));

        // Assert
        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Message, Does.Contain("999"));
    }

    [Test]
    public async Task Handle_WhenCategoryDoesNotExist_DoesNotSaveProduct()
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(categoryId: 999);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(request));

        int productCount = await _dbContext.Products.CountAsync();

        // Assert
        Assert.That(productCount, Is.Zero);
    }

    private static CreateProductRequest CreateValidRequest(int categoryId)
    {
        return new CreateProductRequest("Gaming Mouse",
                                        "Wireless gaming mouse",
                                        99.99m,
                                        categoryId,
                                        1);
    }
}