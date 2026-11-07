using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.ClearCart;

public sealed class ClearCartHandler(AppDbContext dbContext)
{
    public async Task Handle(int buyerId, int cartId, CancellationToken cancellationToken)
    {
        bool cartExists = await dbContext.Carts
                                         .AnyAsync(cart => cart.Id == cartId && cart.BuyerId == buyerId,
                                                   cancellationToken);

        if (!cartExists)
            throw new CartNotFoundException();

        await dbContext.CartItems
                       .Where(item => item.CartId == cartId)
                       .ExecuteDeleteAsync(cancellationToken);
    }
}
