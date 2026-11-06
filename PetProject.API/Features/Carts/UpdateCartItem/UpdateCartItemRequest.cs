namespace PetProject.API.Features.Carts.UpdateCartItem;

public sealed record UpdateCartItemRequest(int? CartId, int Quantity);
