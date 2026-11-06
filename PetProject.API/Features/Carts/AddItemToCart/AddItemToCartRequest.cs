namespace PetProject.API.Features.Carts.AddItemToCart;

public record AddItemToCartRequest(int ProductId, int? CartId, int Quantity);