using PetProject.API.Domain.Products;

namespace PetProject.API.Domain.Carts;

public class CartItem
{
    public int CartId { get; set; }

    public Cart Cart { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
}