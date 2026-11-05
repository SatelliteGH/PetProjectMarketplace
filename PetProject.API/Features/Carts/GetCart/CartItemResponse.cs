namespace PetProject.API.Features.Carts.GetCart;

public record CartItemResponse(int ProductId,
                               string Name,
                               decimal Price,
                               int Quantity,
                               bool IsVisible);