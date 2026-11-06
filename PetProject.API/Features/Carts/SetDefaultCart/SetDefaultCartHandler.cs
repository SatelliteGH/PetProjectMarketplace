using PetProject.API.Features.Carts.Services;

namespace PetProject.API.Features.Carts.SetDefaultCart;

public sealed class SetDefaultCartHandler(CartService cartService)
{
    public async Task<int> Handle(int cartId, int userId, CancellationToken cancellationToken)
    {
        int defaultCartId = await cartService.SetDefaultCart(cartId, userId, cancellationToken);
        return defaultCartId;
    }
}