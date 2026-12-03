using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;

namespace PetProject.Tests.Common.Pagination;

[TestFixture]
public sealed class CursorPaginationTests
{
    [Test]
    public async Task ToCursorPageAsync_WhenMoreItemsExist_ReturnsLimitAndNextCursor()
    {
        // Arrange
        await using PaginationDbContext dbContext = CreateDbContext();
        await SeedItemsAsync(dbContext, "first", "second", "third");

        // Act
        CursorPage<string> page = await dbContext.Items
                                                  .OrderBy(item => item.Id)
                                                  .Select(item => item.Name)
                                                  .ToCursorPageAsync(limit: 2,
                                                                     nextCursorSelector: name => name,
                                                                     CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(page.Items, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(page.HasMore, Is.True);
            Assert.That(page.NextCursor, Is.EqualTo("second"));
        });
    }


    [Test]
    public async Task ToCursorPageAsync_WhenItemsFitInLimit_ReturnsNoNextCursor()
    {
        // Arrange
        await using PaginationDbContext dbContext = CreateDbContext();
        await SeedItemsAsync(dbContext, "first", "second");

        // Act
        CursorPage<string> page = await dbContext.Items
                                                  .OrderBy(item => item.Id)
                                                  .Select(item => item.Name)
                                                  .ToCursorPageAsync(limit: 2,
                                                                     nextCursorSelector: name => name,
                                                                     CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(page.Items, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(page.HasMore, Is.False);
            Assert.That(page.NextCursor, Is.Null);
        });
    }


    [Test]
    public async Task ToCursorPageAsync_WhenLimitIsZero_Throws()
    {
        // Arrange
        await using PaginationDbContext dbContext = CreateDbContext();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                                                                   dbContext.Items
                                                                            .OrderBy(item => item.Id)
                                                                            .Select(item => item.Name)
                                                                            .ToCursorPageAsync(limit: 0,
                                                                                               nextCursorSelector: name => name,
                                                                                               CancellationToken.None));
    }


    private static PaginationDbContext CreateDbContext()
    {
        DbContextOptions<PaginationDbContext> options =
            new DbContextOptionsBuilder<PaginationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new PaginationDbContext(options);
    }


    private static async Task SeedItemsAsync(PaginationDbContext dbContext, params string[] names)
    {
        dbContext.Items.AddRange(names.Select(name => new PaginationItem { Name = name }));

        await dbContext.SaveChangesAsync();
    }


    private sealed class PaginationDbContext(DbContextOptions<PaginationDbContext> options) : DbContext(options)
    {
        public DbSet<PaginationItem> Items => Set<PaginationItem>();
    }


    private sealed class PaginationItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
