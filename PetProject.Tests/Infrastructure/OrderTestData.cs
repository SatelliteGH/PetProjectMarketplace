using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.Tests.Infrastructure;

public readonly record struct OrderItemSeed(int? ProductId,
                                            string ProductName,
                                            decimal UnitPrice,
                                            int Quantity,
                                            OrderStatus Status);

public static class OrderTestData
{
    public static OrderItemSeed Item(Product product,
                                     int quantity,
                                     OrderStatus status = OrderStatus.Pending)
    {
        return new OrderItemSeed(product.Id, product.Name, product.Price, quantity, status);
    }


    public static async Task<User> SeedBuyerAsync(AppDbContext dbContext, string email = "buyer@example.com")
    {
        User buyer = new()
        {
            Email = email,
            PasswordHash = "test-hash",
            Role = new Role { Name = $"Buyer-{email}" }
        };

        dbContext.Users.Add(buyer);
        await dbContext.SaveChangesAsync();

        return buyer;
    }


    public static async Task<User> SeedSellerAsync(AppDbContext dbContext, string email = "seller@example.com")
    {
        User seller = new()
        {
            Email = email,
            PasswordHash = "test-hash",
            Role = new Role { Name = $"Seller-{email}" },
            SellerProfile = new SellerProfile { StoreName = $"Store-{email}" }
        };

        dbContext.Users.Add(seller);
        await dbContext.SaveChangesAsync();

        return seller;
    }


    public static async Task<Category> SeedCategoryAsync(AppDbContext dbContext, string name = "Electronics")
    {
        Category category = new() { Name = name };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync();

        return category;
    }


    public static async Task<Product> SeedProductAsync(AppDbContext dbContext,
                                                       User seller,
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

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync();

        return product;
    }


    public static async Task<Cart> SeedCartAsync(AppDbContext dbContext,
                                                 int buyerId,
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
                ProductId = product.Id,
                Quantity = quantity
            });
        }

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync();

        return cart;
    }


    public static Task<Order> SeedOrderAsync(AppDbContext dbContext,
                                             int buyerId,
                                             params OrderItemSeed[] items)
    {
        return SeedOrderAsync(dbContext, buyerId, DateTimeOffset.UtcNow, items);
    }


    public static async Task<Order> SeedOrderAsync(AppDbContext dbContext,
                                                   int buyerId,
                                                   DateTimeOffset orderDate,
                                                   params OrderItemSeed[] items)
    {
        Order order = new()
        {
            BuyerId = buyerId,
            DeliveryAddress = "Test address 1",
            PaymentWay = OrderPaymentWay.WhenFormed,
            OrderDate = orderDate
        };

        foreach (OrderItemSeed item in items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                Status = item.Status
            });
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        return order;
    }
}
