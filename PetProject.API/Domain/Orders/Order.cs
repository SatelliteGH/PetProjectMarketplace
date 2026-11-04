using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Orders;

public class Order
{
    public int Id { get; set; }

    public int BuyerId { get; set; }

    public User Buyer { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public DateTimeOffset OrderDate { get; set; }
}