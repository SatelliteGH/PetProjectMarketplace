using PetProject.API.Domain.Users;

namespace PetProject.API.Domain.Carts;

public class Cart
{
    public int Id { get; set; }

    public int BuyerId { get; set; }

    public User Buyer { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
