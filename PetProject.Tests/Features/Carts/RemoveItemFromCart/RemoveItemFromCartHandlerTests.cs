using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.RemoveItemFromCart;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Carts.RemoveItemFromCart;

[TestFixture]
[Category("Integration")]
public sealed class RemoveItemFromCartHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private RemoveItemFromCartHandler _sut = null!;
    private readonly ILogger<RemoveItemFromCartHandler> _logger = Substitute.For<ILogger<RemoveItemFromCartHandler>>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new RemoveItemFromCartHandler(_dbContext, _logger);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenItemExists_RemovesItem()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));

        // Act
        await _sut.Handle(buyer.Id, cart.Id, product.Id, CancellationToken.None);

        // Assert
        Cart updatedCart = await GetCartAsync(cart.Id);

        Assert.That(updatedCart.Items, Is.Empty);
    }


    [Test]
    public async Task Handle_WhenCartHasSeveralItems_RemovesOnlyRequestedItem()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product productToRemove = await SeedProductAsync(seller, category, "Remove me");
        Product productToKeep = await SeedProductAsync(seller, category, "Keep me");

        Cart cart = await SeedCartAsync(buyer.Id,
                                        "Main",
                                        isDefault: true,
                                        (productToRemove, 1),
                                        (productToKeep, 3));

        // Act
        await _sut.Handle(buyer.Id, cart.Id, productToRemove.Id, CancellationToken.None);

        // Assert
        Cart updatedCart = await GetCartAsync(cart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updatedCart.Items, Has.Count.EqualTo(1));
            Assert.That(updatedCart.Items.Single().ProductId, Is.EqualTo(productToKeep.Id));
            Assert.That(updatedCart.Items.Single().Quantity, Is.EqualTo(3));
        });
    }


    [Test]
    public async Task Handle_WhenItemDoesNotExist_ThrowsCartItemNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);

        // Act & Assert
        await Assert.ThrowsAsync<CartItemNotFoundException>(() =>
            _sut.Handle(buyer.Id, cart.Id, product.Id, CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenCartDoesNotExist_ThrowsCartItemNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();

        // Act & Assert
        await Assert.ThrowsAsync<CartItemNotFoundException>(() =>
            _sut.Handle(buyer.Id, 999, 1, CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenCartBelongsToAnotherBuyer_ThrowsCartItemNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        User otherBuyer = await SeedBuyerAsync("other@example.com");
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart otherBuyerCart = await SeedCartAsync(otherBuyer.Id, "Other", isDefault: true, (product, 2));

        // Act & Assert
        await Assert.ThrowsAsync<CartItemNotFoundException>(() =>
            _sut.Handle(buyer.Id, otherBuyerCart.Id, product.Id, CancellationToken.None));

        Cart otherBuyerCartAfter = await GetCartAsync(otherBuyerCart.Id);

        Assert.That(otherBuyerCartAfter.Items, Has.Count.EqualTo(1));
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


    private async Task<(User Seller, Category Category)> SeedSellerWithCategoryAsync(
        string email = "seller@example.com")
    {
        User seller = new()
        {
            Email = email,
            PasswordHash = "test-hash",
            Role = new Role { Name = $"Seller-{email}" },
            SellerProfile = new SellerProfile { StoreName = $"Store-{email}" }
        };

        Category category = new() { Name = "Electronics" };

        _dbContext.Users.Add(seller);
        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync();

        return (seller, category);
    }


    private async Task<Product> SeedProductAsync(User seller,
                                                 Category category,
                                                 string name = "Product",
                                                 decimal price = 10m,
                                                 int stock = 10)
    {
        Product product = new()
        {
            Name = name,
            Description = $"{name} description",
            Price = price,
            Stock = stock,
            IsPublished = true,
            IsDeleted = false,
            SellerProfileId = seller.Id,
            CategoryId = category.Id
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync();

        return product;
    }


    private async Task<Cart> SeedCartAsync(int buyerId,
                                           string name,
                                           bool isDefault,
                                           params (Product Product, int Quantity)[] items)
    {
        Cart cart = new()
        {
            BuyerId = buyerId,
            Name = name,
            IsDefault = isDefault
        };

        foreach ((Product product, int quantity) in items)
        {
            cart.Items.Add(new CartItem
            {
                Product = product,
                Quantity = quantity
            });
        }

        _dbContext.Carts.Add(cart);
        await _dbContext.SaveChangesAsync();

        return cart;
    }


    private async Task<Cart> GetCartAsync(int cartId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Carts
                              .AsNoTracking()
                              .Include(cart => cart.Items)
                              .SingleAsync(cart => cart.Id == cartId);
    }
}
