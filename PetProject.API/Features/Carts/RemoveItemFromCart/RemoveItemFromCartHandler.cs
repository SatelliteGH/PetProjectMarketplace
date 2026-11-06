using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.RemoveItemFromCart;

public sealed class RemoveItemFromCartHandler(AppDbContext dbContext)
{
    public async Task Handle(int buyerId, int cartId, int productId, CancellationToken cancellationToken)
    {
        CartItem? cartItem = await dbContext.CartItems
                                            .Include(item => item.Cart)
                                            .SingleOrDefaultAsync(item => item.CartId == cartId && item.ProductId == productId,
                                                                  cancellationToken);

        if (cartItem is null || cartItem.Cart.BuyerId != buyerId)
            throw new CartItemNotFoundException();

        dbContext.CartItems.Remove(cartItem);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
