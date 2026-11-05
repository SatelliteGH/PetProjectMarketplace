namespace PetProject.API.Features.Carts.GetCart;

public record GetCartResponse(ICollection<CartItemResponse> Items);