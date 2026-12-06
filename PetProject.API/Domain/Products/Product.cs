using PetProject.API.Domain.Orders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Products;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public bool IsPublished { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }

    public bool IsDeleted { get; set; }

    public int SellerProfileId { get; set; }

    public SellerProfile SellerProfile { get; set; } = null!;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public bool IsVisible => IsPublished && !IsDeleted;
}