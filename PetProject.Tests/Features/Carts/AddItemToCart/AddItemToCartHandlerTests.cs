using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.AddItemToCart;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Carts.AddItemToCart;

[TestFixture]
[Category("Integration")]
public sealed class AddItemToCartHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private AddItemToCartHandler _sut = null!;
    private readonly ILogger<AddItemToCartHandler> _logger = Substitute.For<ILogger<AddItemToCartHandler>>();


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new AddItemToCartHandler(_dbContext, new CartService(_dbContext), _logger);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenBuyerHasNoDefaultCart_CreatesDefaultCartAndAddsItem()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 10);

        // Act
        await _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 3), CancellationToken.None);

        // Assert
        Cart? defaultCart = await GetDefaultCartAsync(buyer.Id);

        Assert.That(defaultCart, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(defaultCart!.Name, Is.EqualTo("Default"));
            Assert.That(defaultCart.IsDefault, Is.True);
            Assert.That(defaultCart.Items, Has.Count.EqualTo(1));
            Assert.That(defaultCart.Items.Single().ProductId, Is.EqualTo(product.Id));
            Assert.That(defaultCart.Items.Single().Quantity, Is.EqualTo(3));
        });
    }


    [Test]
    public async Task Handle_WhenDefaultCartAlreadyExists_AddsItemToDefaultCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart defaultCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);

        // Act
        await _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 2), CancellationToken.None);

        // Assert
        Cart updatedCart = await GetCartAsync(defaultCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updatedCart.Items, Has.Count.EqualTo(1));
            Assert.That(updatedCart.Items.Single().ProductId, Is.EqualTo(product.Id));
            Assert.That(updatedCart.Items.Single().Quantity, Is.EqualTo(2));
        });
    }


    [Test]
    public async Task Handle_WhenProductIsAlreadyInDefaultCart_IncreasesQuantity()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 10);
        Cart defaultCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 2));

        // Act
        await _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 3), CancellationToken.None);

        // Assert
        Cart updatedCart = await GetCartAsync(defaultCart.Id);

        Assert.That(updatedCart.Items.Single().Quantity, Is.EqualTo(5));
    }


    [Test]
    public async Task Handle_WhenCartIdIsProvided_AddsItemToThatCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart defaultCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);
        Cart saleCart = await SeedCartAsync(buyer.Id, "Sale", isDefault: false);

        // Act
        await _sut.Handle(buyer.Id,
                          new AddItemToCartRequest(product.Id, saleCart.Id, 2),
                          CancellationToken.None);

        // Assert
        Cart updatedSaleCart = await GetCartAsync(saleCart.Id);
        Cart unchangedDefaultCart = await GetCartAsync(defaultCart.Id);

        Assert.Multiple(() =>
        {
            Assert.That(updatedSaleCart.Items, Has.Count.EqualTo(1));
            Assert.That(updatedSaleCart.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(unchangedDefaultCart.Items, Is.Empty);
        });
    }


    [Test]
    public async Task Handle_WhenCartBelongsToAnotherBuyer_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        User otherBuyer = await SeedBuyerAsync("other@example.com");
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);
        Cart otherCart = await SeedCartAsync(otherBuyer.Id, "Other", isDefault: true);

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, otherCart.Id, 1), CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenCartDoesNotExist_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category);

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, 999, 1), CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenProductDoesNotExist_ThrowsProductNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();

        // Act & Assert
        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(999, null, 1), CancellationToken.None));
    }


    [TestCase(false, false)]
    [TestCase(true, true)]
    public async Task Handle_WhenProductIsNotSellable_ThrowsProductNotFoundException(bool isPublished, bool isDeleted)
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, isPublished: isPublished, isDeleted: isDeleted);

        // Act & Assert
        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 1), CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenRequestedQuantityExceedsStock_ThrowsProductInsufficientStockException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 5);

        // Act & Assert
        await Assert.ThrowsAsync<ProductInsufficientStockException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 6), CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenExistingAndRequestedQuantitiesExceedStock_ThrowsProductInsufficientStockException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 5);
        Cart defaultCart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (product, 3));

        // Act & Assert
        await Assert.ThrowsAsync<ProductInsufficientStockException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 3), CancellationToken.None));

        Cart unchangedCart = await GetCartAsync(defaultCart.Id);

        Assert.That(unchangedCart.Items.Single().Quantity, Is.EqualTo(3));
    }


    [Test]
    public async Task Handle_WhenStockIsInsufficient_DoesNotCreateCart()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        (User seller, Category category) = await SeedSellerWithCategoryAsync();
        Product product = await SeedProductAsync(seller, category, stock: 2);

        // Act & Assert
        await Assert.ThrowsAsync<ProductInsufficientStockException>(() =>
            _sut.Handle(buyer.Id, new AddItemToCartRequest(product.Id, null, 3), CancellationToken.None));

        await using AppDbContext dbContext = _database.CreateContext();
        bool cartExists = await dbContext.Carts.AnyAsync(cart => cart.BuyerId == buyer.Id);

        Assert.That(cartExists, Is.False);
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
                                                 int stock = 10,
                                                 bool isPublished = true,
                                                 bool isDeleted = false)
    {
        Product product = new()
        {
            Name = name,
            Description = $"{name} description",
            Price = price,
            Stock = stock,
            IsPublished = isPublished,
            IsDeleted = isDeleted,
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


    private async Task<Cart?> GetDefaultCartAsync(int buyerId)
    {
        await using AppDbContext dbContext = _database.CreateContext();

        return await dbContext.Carts
                              .AsNoTracking()
                              .Include(cart => cart.Items)
                              .SingleOrDefaultAsync(cart => cart.BuyerId == buyerId && cart.IsDefault);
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
