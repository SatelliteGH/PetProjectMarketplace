using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.CreateCart;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Carts.CreateCart;

[TestFixture]
[Category("Integration")]
public sealed class CreateCartHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private CreateCartHandler _sut = null!;
    private readonly ILogger<CreateCartHandler> _logger = Substitute.For<ILogger<CreateCartHandler>>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new CreateCartHandler(_logger, new CartService(_dbContext));
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenBuyerHasNoCarts_CreatesDefaultCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();

        // Act
        int cartId = await _sut.Handle(new CreateCartRequest("Main"), buyer.Id, CancellationToken.None);

        // Assert
        Cart cart = await GetCartAsync(cartId);

        Assert.Multiple(() =>
        {
            Assert.That(cart.BuyerId, Is.EqualTo(buyer.Id));
            Assert.That(cart.Name, Is.EqualTo("Main"));
            Assert.That(cart.IsDefault, Is.True);
        });
    }


    [Test]
    public async Task Handle_WhenBuyerAlreadyHasDefaultCart_CreatesNonDefaultCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        Cart existingCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);

        // Act
        int cartId = await _sut.Handle(new CreateCartRequest("Sale"), buyer.Id, CancellationToken.None);

        // Assert
        Cart newCart = await GetCartAsync(cartId);
        Cart? unchangedCart = await GetCartAsync(existingCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(newCart.IsDefault, Is.False);
            Assert.That(unchangedCart!.IsDefault, Is.True);
        });
    }


    [Test]
    public async Task Handle_WhenIsDefaultIsRequested_MovesDefaultFlagToNewCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        Cart existingCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);

        // Act
        int cartId = await _sut.Handle(new CreateCartRequest("Sale", IsDefault: true),
                                       buyer.Id,
                                       CancellationToken.None);

        // Assert
        Cart newCart = await GetCartAsync(cartId);
        Cart? previousCart = await GetCartAsync(existingCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(newCart.IsDefault, Is.True);
            Assert.That(previousCart!.IsDefault, Is.False);
        });
    }


    [Test]
    public async Task Handle_WhenNameHasSurroundingWhitespace_SavesTrimmedName()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();

        // Act
        int cartId = await _sut.Handle(new CreateCartRequest("  Main  "), buyer.Id, CancellationToken.None);

        // Assert
        Cart cart = await GetCartAsync(cartId);

        Assert.That(cart.Name, Is.EqualTo("Main"));
    }


    [Test]
    public async Task Handle_WhenAnotherBuyerHasDefaultCart_DoesNotAffectIt()
    {
        // Arrange
        User firstBuyer = await SeedBuyerAsync("first@example.com");
        User secondBuyer = await SeedBuyerAsync("second@example.com");

        Cart secondBuyerCart = await SeedCartAsync(secondBuyer.Id, "Second", isDefault: true);

        // Act
        int cartId = await _sut.Handle(new CreateCartRequest("First", IsDefault: true),
                                       firstBuyer.Id,
                                       CancellationToken.None);

        // Assert
        Cart newCart = await GetCartAsync(cartId);
        Cart? otherCart = await GetCartAsync(secondBuyerCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(newCart.IsDefault, Is.True);
            Assert.That(otherCart!.IsDefault, Is.True);
        });
    }


    private async Task<User> SeedBuyerAsync(string email = "buyer@example.com")
    {
        User buyer = new()
        {
            Email = email,
            PasswordHash = "test-hash",
            Role = new Role { Name = $"Buyer-{email}" }
        };

        _dbContext.Users.Add(buyer);
        await _dbContext.SaveChangesAsync();

        return buyer;
    }


    private async Task<Cart> SeedCartAsync(int buyerId, string name, bool isDefault)
    {
        Cart cart = new()
        {
            BuyerId = buyerId,
            Name = name,
            IsDefault = isDefault
        };

        _dbContext.Carts.Add(cart);
        await _dbContext.SaveChangesAsync();

        return cart;
    }


    private async Task<Cart> GetCartAsync(int cartId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Carts
                              .AsNoTracking()
                              .SingleAsync(cart => cart.Id == cartId);
    }
}
