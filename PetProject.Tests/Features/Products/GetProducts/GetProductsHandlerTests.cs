using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Products.GetProducts;
using PetProject.API.Infrastructure.Persistence;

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
        _sut = new GetProductsHandler(_dbContext);
    }


    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }


    [Test]
    public async Task Handle_WhenProductsExist_ReturnsPublishedProducts()
    {
        Category category = new() { Name = "Food" };
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
                Type = UserType.Seller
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

        IReadOnlyList<ProductResponse> result = await _sut.Handle();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Name, Is.EqualTo("Cat Food"));
            Assert.That(result[0].Price, Is.EqualTo(25.50m));
            Assert.That(result[0].CategoryName, Is.EqualTo("Food"));
            Assert.That(result[0].StoreName, Is.EqualTo("Pet Store"));
        });
    }


    [Test]
    public async Task Handle_WhenNoProductsExist_ReturnsEmptyList()
    {
        IReadOnlyList<ProductResponse> result = await _sut.Handle();

        Assert.That(result, Is.Empty);
    }


    [Test]
    public async Task Handle_WhenUnpublishedProductsExist_ExcludesThem()
    {
        Category category = new() { Name = "Food" };
        SellerProfile seller = new()
        {
            StoreName = "Pet Store",
            User = new User
            {
                Email = "seller@example.com",
                PasswordHash = "test-hash",
                Type = UserType.Seller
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

        IReadOnlyList<ProductResponse> result = await _sut.Handle();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Name, Is.EqualTo("Published Food"));
    }
}