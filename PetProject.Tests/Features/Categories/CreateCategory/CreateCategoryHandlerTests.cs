using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Categories.CreateCategory;
using PetProject.API.Infrastructure.Caching;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Categories.CreateCategory;

[TestFixture]
public sealed class CreateCategoryHandlerTests
{
    private AppDbContext _dbContext = null!;
    private CreateCategoryHandler _handler = null!;
    private readonly ILogger<CreateCategoryHandler> _logger = Substitute.For<ILogger<CreateCategoryHandler>>();
    private readonly ICacheService _cache = Substitute.For<ICacheService>();

    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _handler = new CreateCategoryHandler(_dbContext, _logger, _cache);
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenRequestIsValid_SavesCategoryAndReturnsId()
    {
        // Arrange
        CreateCategoryRequest request = new("Electronics");

        // Act
        int categoryId = await _handler.Handle(request);

        // Assert
        Category? category = await _dbContext.Categories.SingleOrDefaultAsync(category => category.Id == categoryId);

        Assert.That(categoryId, Is.GreaterThan(0));
        Assert.That(category, Is.Not.Null);
        Assert.That(category!.Name, Is.EqualTo("Electronics"));
    }


    [Test]
    public async Task Handle_WhenNameHasSurroundingWhitespace_SavesTrimmedName()
    {
        // Arrange
        CreateCategoryRequest request = new("  Electronics  ");

        // Act
        int categoryId = await _handler.Handle(request);

        // Assert
        Category? category = await _dbContext.Categories.SingleOrDefaultAsync(category => category.Id == categoryId);

        Assert.That(category, Is.Not.Null);
        Assert.That(category!.Name, Is.EqualTo("Electronics"));
    }
}