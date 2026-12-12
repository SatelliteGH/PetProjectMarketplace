using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Users.UpdateDisplayName;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Users.UpdateDisplayName;

[TestFixture]
public sealed class UpdateDisplayNameHandlerTests
{
    private AppDbContext _dbContext = null!;
    private UpdateDisplayNameHandler _handler = null!;


    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _handler = new UpdateDisplayNameHandler(_dbContext);
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenUserExists_UpdatesTrimmedDisplayName()
    {
        // Arrange
        User user = new()
        {
            Email = "buyer@example.com",
            PasswordHash = "test-hash",
            Role = new Role { Name = "Buyer" }
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();

        UpdateDisplayNameRequest request = new("  New Name  ");

        // Act
        await _handler.Handle(user.Id, request, CancellationToken.None);

        // Assert
        User updatedUser = await _dbContext.Users.SingleAsync(updated => updated.Id == user.Id);
        Assert.That(updatedUser.DisplayName, Is.EqualTo("New Name"));
    }


    [Test]
    public async Task Handle_WhenUserDoesNotExist_ThrowsUserNotFoundException()
    {
        // Arrange
        UpdateDisplayNameRequest request = new("New Name");

        // Act
        Func<Task> act = () => _handler.Handle(999, request, CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<UserNotFoundException>(act);
    }
}
