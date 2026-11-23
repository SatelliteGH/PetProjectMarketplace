using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.UpdateCartItem;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Carts.UpdateCartItem;

[TestFixture]
[Category("Integration")]
public sealed class UpdateCartItemHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private UpdateCartItemHandler _sut = null!;
    private readonly ILogger<UpdateCartItemHandler> _logger = Substitute.For<ILogger<UpdateCartItemHandler>>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new UpdateCartItemHandler(_dbContext, _logger);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenItemExists_UpdatesQuantity()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));

        // Act
        await _sut.Handle(buyer.Id, cart.Id, product.Id, new UpdateCartItemRequest(null, 5), CancellationToken.None);

        // Assert
        Cart updatedCart = await GetCartAsync(cart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updatedCart.Items, Has.Count.EqualTo(1));
            Assert.That(updatedCart.Items.Single().Quantity, Is.EqualTo(5));
        });
    }


    [Test]
    public async Task Handle_WhenTargetCartIsProvided_MovesItemToAnotherCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart sourceCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));
        Cart targetCart = await SeedCartAsync(buyer.Id, "Sale", isDefault: false);

        // Act
        await _sut.Handle(buyer.Id,
                          sourceCart.Id,
                          product.Id,
                          new UpdateCartItemRequest(targetCart.Id, 4),
                          CancellationToken.None);

        // Assert
        Cart sourceCartAfter = await GetCartAsync(sourceCart.Id);
        Cart targetCartAfter = await GetCartAsync(targetCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(sourceCartAfter.Items, Is.Empty);
            Assert.That(targetCartAfter.Items, Has.Count.EqualTo(1));
            Assert.That(targetCartAfter.Items.Single().ProductId, Is.EqualTo(product.Id));
            Assert.That(targetCartAfter.Items.Single().Quantity, Is.EqualTo(4));
        });
    }


    [Test]
    public async Task Handle_WhenTargetCartBelongsToAnotherBuyer_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        User otherBuyer = await SeedBuyerAsync("other@example.com");
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart sourceCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));
        Cart otherBuyerCart = await SeedCartAsync(otherBuyer.Id, "Other", isDefault: true);

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(buyer.Id,
                        sourceCart.Id,
                        product.Id,
                        new UpdateCartItemRequest(otherBuyerCart.Id, 4),
                        CancellationToken.None));

        Cart sourceCartAfter = await GetCartAsync(sourceCart.Id);
        Cart otherBuyerCartAfter = await GetCartAsync(otherBuyerCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(sourceCartAfter.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(otherBuyerCartAfter.Items, Is.Empty);
        });
    }


    [Test]
    public async Task Handle_WhenTargetCartDoesNotExist_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart sourceCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(buyer.Id,
                        sourceCart.Id,
                        product.Id,
                        new UpdateCartItemRequest(999, 4),
                        CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenTargetCartAlreadyContainsProduct_ThrowsCartItemAlreadyExistsException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart sourceCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));
        Cart targetCart = await SeedCartAsync(buyer.Id, "Sale", isDefault: false, (product, 1));

        // Act & Assert
        await Assert.ThrowsAsync<CartItemAlreadyExistsException>(() =>
            _sut.Handle(buyer.Id,
                        sourceCart.Id,
                        product.Id,
                        new UpdateCartItemRequest(targetCart.Id, 4),
                        CancellationToken.None));

        Cart sourceCartAfter = await GetCartAsync(sourceCart.Id);
        Cart targetCartAfter = await GetCartAsync(targetCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(sourceCartAfter.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(targetCartAfter.Items.Single().Quantity, Is.EqualTo(1));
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
            _sut.Handle(buyer.Id, cart.Id, product.Id, new UpdateCartItemRequest(null, 2), CancellationToken.None));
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
            _sut.Handle(buyer.Id,
                        otherBuyerCart.Id,
                        product.Id,
                        new UpdateCartItemRequest(null, 4),
                        CancellationToken.None));

        Cart otherBuyerCartAfter = await GetCartAsync(otherBuyerCart.Id);

        Assert.That(otherBuyerCartAfter.Items.Single().Quantity, Is.EqualTo(2));
    }


    [Test]
    public async Task Handle_WhenQuantityExceedsStock_ThrowsProductInsufficientStockException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 5);
        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 1));

        // Act & Assert
        await Assert.ThrowsAsync<ProductInsufficientStockException>(() =>
            _sut.Handle(buyer.Id, cart.Id, product.Id, new UpdateCartItemRequest(null, 6), CancellationToken.None));

        Cart unchangedCart = await GetCartAsync(cart.Id);

        Assert.That(unchangedCart.Items.Single().Quantity, Is.EqualTo(1));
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
