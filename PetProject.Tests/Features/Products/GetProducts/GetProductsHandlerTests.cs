using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Features.Products.GetProducts;

[TestFixture]
public sealed class GetProductsHandlerTests
{
    private AppDbContext _dbContext = null!;
    private GetProductsHandler _sut = null!;


    [SetUp]
    public void SetUp()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
                                                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                                                .Options;

        _dbContext = new AppDbContext(options);
        _sut = new GetProductsHandler(new ProductCatalogQuery(_dbContext));
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenProductsExist_ReturnsPublishedProducts()
    {
        // Arrange
        Category category = new() { Name = "Food" };
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
            }
        };

        Product product = new()
        {
            Name = "Cat Food",
            Description = "Dry food",
            Price = 25.50m,
            IsPublished = true,
            Category = category,
            SellerProfile = seller
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(new GetProductsRequest());

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(page.Items[0].Name, Is.EqualTo("Cat Food"));
            Assert.That(page.Items[0].Price, Is.EqualTo(25.50m));
            Assert.That(page.Items[0].CategoryName, Is.EqualTo("Food"));
            Assert.That(page.Items[0].StoreName, Is.EqualTo("Pet Store"));
        });
    }


    [Test]
    public async Task Handle_WhenNoProductsExist_ReturnsEmptyList()
    {
        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(new GetProductsRequest());

        // Assert
        Assert.That(page.Items, Is.Empty);
    }


    [Test]
    public async Task Handle_WhenUnpublishedProductsExist_ExcludesThem()
    {
        // Arrange
        Category category = new() { Name = "Food" };
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
                Role = new Role { Name = "Seller" },
                RoleId = 1
            }
        };

        _dbContext.Products.AddRange(new Product
                                     {
                                         Name = "Published Food",
                                         Description = "Available product",
                                         Price = 20m,
                                         IsPublished = true,
                                         Category = category,
                                         SellerProfile = seller
                                     },
                                     new Product
                                     {
                                         Name = "Draft Food",
                                         Description = "Not available",
                                         Price = 30m,
                                         IsPublished = false,
                                         Category = category,
                                         SellerProfile = seller
                                     });

        await _dbContext.SaveChangesAsync();

        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(new GetProductsRequest());

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.That(page.Items[0].Name, Is.EqualTo("Published Food"));
    }


    [Test]
    public async Task Handle_WhenCategoryIdIsSpecified_ReturnsOnlyProductsFromCategory()
    {
        // Arrange
        Category food = new() { Name = "Food" };
        Category toys = new() { Name = "Toys" };

        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
                Role = new Role { Name = "Seller" },
                RoleId = 1
            }
        };

        _dbContext.Products.AddRange(new Product
                                     {
                                         Name = "Cat Food",
                                         Description = "Food",
                                         Price = 20m,
                                         IsPublished = true,
                                         Category = food,
                                         SellerProfile = seller
                                     },
                                     new Product
                                     {
                                         Name = "Cat Toy",
                                         Description = "Toy",
                                         Price = 10m,
                                         IsPublished = true,
                                         Category = toys,
                                         SellerProfile = seller
                                     });

        await _dbContext.SaveChangesAsync();

        GetProductsRequest request = new(food.Id, null, null);

        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(request);

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.That(page.Items[0].Name, Is.EqualTo("Cat Food"));
    }


    [Test]
    public async Task Handle_WhenPriceRangeIsSpecified_ReturnsProductsWithinRange()
    {
        // Arrange
        Category category = new() { Name = "Food" };

        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
                Role = new Role { Name = "Seller" },
                RoleId = 1
            }
        };

        _dbContext.Products.AddRange(new Product
                                     {
                                         Name = "Cheap Food",
                                         Description = "Cheap",
                                         Price = 5m,
                                         IsPublished = true,
                                         Category = category,
                                         SellerProfile = seller
                                     },
                                     new Product
                                     {
                                         Name = "Medium Food",
                                         Description = "Medium",
                                         Price = 25m,
                                         IsPublished = true,
                                         Category = category,
                                         SellerProfile = seller
                                     },
                                     new Product
                                     {
                                         Name = "Expensive Food",
                                         Description = "Expensive",
                                         Price = 100m,
                                         IsPublished = true,
                                         Category = category,
                                         SellerProfile = seller
                                     });

        await _dbContext.SaveChangesAsync();

        GetProductsRequest request = new(null, 10m, 50m);

        // Act
        CursorPage<ProductResponse> page = await _sut.Handle(request);

        // Assert
        Assert.That(page.Items, Has.Count.EqualTo(1));
        Assert.That(page.Items[0].Name, Is.EqualTo("Medium Food"));
    }
}
