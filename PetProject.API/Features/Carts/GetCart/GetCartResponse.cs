namespace PetProject.API.Features.Carts.GetCart;

public record GetCartResponse(int Id,
                              string Name,
                              bool IsDefault,
                              ICollection<CartItemResponse> Items);
