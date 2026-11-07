using Microsoft.EntityFrameworkCore;
using NSubstitute;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Categories.Caching;
using PetProject.API.Features.Categories.GetCategories;
using PetProject.API.Infrastructure.Caching;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Categories.GetCategories;

[TestFixture]
public sealed class GetCategoriesHandlerTests
{
    private AppDbContext _dbContext = null!;
    private GetCategoriesHandler _sut = null!;
    private readonly ICacheService _cache = Substitute.For<ICacheService>();
    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _cache.TryGetAsync<IReadOnlyList<CategoryResponse>>(CategoriesCache.CacheKey, Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<IReadOnlyList<CategoryResponse>?>(null));

        _dbContext = new AppDbContext(options);
        _sut = new GetCategoriesHandler(_dbContext, _cache);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task Handle_WhenCategoriesExist_ReturnsAllCategories()
    {
        // Arrange
        _dbContext.Categories.AddRange(new Category { Name = "Electronics" },
                                       new Category { Name = "Books" });

        await _dbContext.SaveChangesAsync();

        // Act
        IReadOnlyList<CategoryResponse> result = await _sut.Handle();

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result.Select(category => category.Name), Is.EquivalentTo(["Electronics", "Books"]));
    }

    [Test]
    public async Task Handle_WhenNoCategoriesExist_ReturnsEmptyList()
    {
        // Act
        IReadOnlyList<CategoryResponse> result = await _sut.Handle();

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task Handle_ReturnsCategoryIds()
    {
        // Arrange
        Category category = new() { Name = "Electronics" };
        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync();

        // Act
        IReadOnlyList<CategoryResponse> result = await _sut.Handle();

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(category.Id));
    }

    [Test]
    public async Task Handle_WhenCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();

        // Act
        Func<Task> act = async () => await _sut.Handle(cancellationTokenSource.Token);

        // Assert
        await Assert.ThrowsAsync<OperationCanceledException>(act);
    }
}