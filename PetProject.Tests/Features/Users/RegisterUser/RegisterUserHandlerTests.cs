using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Users.RegisterUser;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Users.RegisterUser;

[TestFixture]
public sealed class RegisterUserHandlerTests
{
    private AppDbContext _dbContext = null!;
    private PasswordHasher<User> _passwordHasher = null!;
    private RegisterUserHandler _handler = null!;
    private readonly ILogger<RegisterUserHandler> _logger = Substitute.For<ILogger<RegisterUserHandler>>();

    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _passwordHasher = new PasswordHasher<User>();
        _handler = new RegisterUserHandler(_dbContext, _passwordHasher, _logger);

        _dbContext.Roles.AddRange(new Role { Name = "Buyer" },
                                  new Role { Name = "Seller" },
                                  new Role { Name = "Admin" });

        _dbContext.SaveChanges();
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenBuyerRequestIsValid_SavesBuyerAndReturnsId()
    {
        // Arrange
        RegisterUserRequest request = new(
            "  buyer@example.com  ",
            "password123",
            "Buyer",
            null);

        // Act
        int userId = await _handler.Handle(request);

        // Assert
        User? user = await _dbContext.Users
                                     .Include(user => user.SellerProfile)
                                     .Include(user => user.Role)
                                     .SingleOrDefaultAsync(user => user.Id == userId);

        Assert.That(userId, Is.GreaterThan(0));
        Assert.That(user, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(user!.Email, Is.EqualTo("buyer@example.com"));
            Assert.That(user.DisplayName, Does.Match("^User-[0-9a-f]{32}$"));
            Assert.That(user.Role, Is.Not.Null);
            Assert.That(user.Role.Name, Is.EqualTo("Buyer"));
            Assert.That(user.SellerProfile, Is.Null);
        });
    }


    [Test]
    public async Task Handle_WhenRequestIsValid_HashesPassword()
    {
        // Arrange
        RegisterUserRequest request = new(
            "buyer@example.com",
            "password123",
            "Buyer",
            null);

        // Act
        int userId = await _handler.Handle(request);

        // Assert
        User user = await _dbContext.Users.SingleAsync(user => user.Id == userId);

        PasswordVerificationResult verificationResult =
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordHash, Is.Not.EqualTo(request.Password));
            Assert.That(verificationResult, Is.EqualTo(PasswordVerificationResult.Success));
        });
    }


    [Test]
    public async Task Handle_WhenSellerRequestIsValid_SavesSellerProfile()
    {
        // Arrange
        RegisterUserRequest request = new(
            "seller@example.com",
            "password123",
            "Seller",
            "  Best Store  ");

        // Act
        int userId = await _handler.Handle(request);

        // Assert
        User? user = await _dbContext.Users
                                     .Include(user => user.Role)
                                     .Include(user => user.SellerProfile)
                                     .SingleOrDefaultAsync(user => user.Id == userId);

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Role.Name, Is.EqualTo("Seller"));
        Assert.That(user.SellerProfile, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(user.SellerProfile!.UserId, Is.EqualTo(userId));
            Assert.That(user.SellerProfile.StoreName, Is.EqualTo("Best Store"));
        });
    }


    [Test]
    public async Task Handle_WhenEmailAlreadyExists_ThrowsUserAlreadyExistsException()
    {
        // Arrange
        RegisterUserRequest firstRequest = new(
            "buyer@example.com",
            "password123",
            "Buyer",
            null);

        RegisterUserRequest secondRequest = new(
            "  buyer@example.com  ",
            "password456",
            "Buyer",
            null);

        await _handler.Handle(firstRequest);

        // Act
        await Assert.ThrowsAsync<UserAlreadyExistsException>(() => _handler.Handle(secondRequest));

        // Assert
        int userCount = await _dbContext.Users.CountAsync();

        Assert.That(userCount, Is.EqualTo(1));
    }
}