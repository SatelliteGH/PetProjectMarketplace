using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Carts;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.Services;

public sealed class CartService(AppDbContext dbContext)
{
    public async Task<Cart> CreateCart(int buyerId,
                                       string name,
                                       bool isDefault,
                                       CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction = await dbContext.Database
                                                                       .BeginTransactionAsync(cancellationToken);

        bool buyerHasCarts = await dbContext.Carts
                                            .AnyAsync(cart => cart.BuyerId == buyerId, cancellationToken);

        // The first cart of a buyer becomes the default one automatically.
        bool makeDefault = isDefault || !buyerHasCarts;

        if (makeDefault && buyerHasCarts)
        {
            await dbContext.Carts
                           .Where(cart => cart.BuyerId == buyerId && cart.IsDefault)
                           .ExecuteUpdateAsync(setters => setters.SetProperty(cart => cart.IsDefault, false),
                                               cancellationToken);
        }

        Cart cart = new()
        {
            BuyerId = buyerId,
            Name = name,
            IsDefault = makeDefault
        };

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return cart;
    }
}
