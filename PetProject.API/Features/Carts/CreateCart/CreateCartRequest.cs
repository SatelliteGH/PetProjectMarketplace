namespace PetProject.API.Features.Carts.CreateCart;

public sealed record CreateCartRequest(string Name, bool IsDefault = false);
