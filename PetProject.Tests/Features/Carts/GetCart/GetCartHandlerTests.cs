using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Carts.GetCart;
using PetProject.API.Infrastructure.Persistence;
using PetProject.Tests.Infrastructure;

namespace PetProject.Tests.Features.Carts.GetCart;

[TestFixture]
[Category("Integration")]
public sealed class GetCartHandlerTests
{
    private PostgresTestDatabase _database = null!;
    private AppDbContext _dbContext = null!;
    private GetCartHandler _sut = null!;


    [SetUp]
    public async Task SetUp()
    {
        _database = await PostgresTestDatabase.CreateAsync();
        _dbContext = _database.CreateContext();
        _sut = new GetCartHandler(_dbContext);
    }


    [TearDown]
    public async Task TearDown()
    {
        _dbContext.Dispose();
        await _database.DisposeAsync();
    }


    [Test]
    public async Task Handle_WhenCartBelongsToBuyer_ReturnsCartWithItems()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        User seller = await SeedSellerAsync();
        Category category = await SeedCategoryAsync();

        Product mouse = await SeedProductAsync(seller, category, "Gaming Mouse", 25.50m);
        Product keyboard = await SeedProductAsync(seller, category, "Keyboard", 99.99m);

        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true, (mouse, 2), (keyboard, 1));

        // Act
        GetCartResponse result = await _sut.Handle(cart.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.EqualTo(cart.Id));
            Assert.That(result.Name, Is.EqualTo("Main"));
            Assert.That(result.IsDefault, Is.True);
            Assert.That(result.Items, Has.Count.EqualTo(2));
        });

        CartItemResponse mouseItem = result.Items.Single(item => item.ProductId == mouse.Id);

        Assert.Multiple(() =>
        {
            Assert.That(mouseItem.Name, Is.EqualTo("Gaming Mouse"));
            Assert.That(mouseItem.Price, Is.EqualTo(25.50m));
            Assert.That(mouseItem.Quantity, Is.EqualTo(2));
            Assert.That(mouseItem.IsVisible, Is.True);
        });
    }


    [Test]
    public async Task Handle_WhenCartBelongsToAnotherBuyer_ThrowsCartNotFoundException()
    {
        // Arrange
        User cartOwner = await SeedBuyerAsync("owner@example.com");
        User stranger = await SeedBuyerAsync("stranger@example.com");

        Cart cart = await SeedCartAsync(cartOwner.Id, "Owner cart", isDefault: true);

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(cart.Id, stranger.Id, CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenCartDoesNotExist_ThrowsCartNotFoundException()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();

        // Act & Assert
        await Assert.ThrowsAsync<CartNotFoundException>(() =>
            _sut.Handle(999, buyer.Id, CancellationToken.None));
    }


    [Test]
    public async Task Handle_WhenCartIsEmpty_ReturnsEmptyItems()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        Cart cart = await SeedCartAsync(buyer.Id, "Main", isDefault: true);

        // Act
        GetCartResponse result = await _sut.Handle(cart.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.That(result.Items, Is.Empty);
    }


    [Test]
    public async Task Handle_WhenProductIsNotVisible_SetsIsVisibleFalse()
    {
        // Arrange
        User buyer = await SeedBuyerAsync();
        User seller = await SeedSellerAsync();
        Category category = await SeedCategoryAsync();

        Product visibleProduct = await SeedProductAsync(seller, category, "Visible", 10m);
        Product unpublishedProduct = await SeedProductAsync(seller, category, "Unpublished", 20m, isPublished: false);
        Product deletedProduct = await SeedProductAsync(seller, category, "Deleted", 30m, isDeleted: true);

        Cart cart = await SeedCartAsync(buyer.Id,
                                        "Main",
                                        isDefault: true,
                                        (visibleProduct, 1),
                                        (unpublishedProduct, 1),
                                        (deletedProduct, 1));

        // Act
        GetCartResponse result = await _sut.Handle(cart.Id, buyer.Id, CancellationToken.None);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Items.Single(item => item.ProductId == visibleProduct.Id).IsVisible, Is.True);
            Assert.That(result.Items.Single(item => item.ProductId == unpublishedProduct.Id).IsVisible, Is.False);
            Assert.That(result.Items.Single(item => item.ProductId == deletedProduct.Id).IsVisible, Is.False);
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


    private async Task<User> SeedSellerAsync(string email = "seller@example.com")
    {
        User seller = new()
        {
            Email = email,
            PasswordHash = "test-hash",
            Role = new Role { Name = $"Seller-{email}" },
            SellerProfile = new SellerProfile { StoreName = "Pet Store" }
        };

        _dbContext.Users.Add(seller);
        await _dbContext.SaveChangesAsync();

        return seller;
    }


    private async Task<Category> SeedCategoryAsync(string name = "Electronics")
    {
        Category category = new() { Name = name };

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync();

        return category;
    }


    private async Task<Product> SeedProductAsync(User seller,
                                                 Category category,
                                                 string name,
                                                 decimal price,
                                                 bool isPublished = true,
                                                 bool isDeleted = false)
    {
        Product product = new()
        {
            Name = name,
            Description = $"{name} description",
            Price = price,
            Stock = 10,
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
}
