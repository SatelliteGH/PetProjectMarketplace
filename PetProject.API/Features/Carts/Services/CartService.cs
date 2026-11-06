using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.Services;

public sealed class CartService(AppDbContext dbContext)
{
    public async Task<Cart> CreateCart(int buyerId,
                                       string name,
                                       bool isDefault,
                                       CancellationToken cancellationToken,
                                       IDbContextTransaction? transaction = null)
    {
        IDbContextTransaction? currentTransaction = transaction;

        if (currentTransaction is null)
            currentTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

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

        if (transaction is null)
            await currentTransaction.CommitAsync(cancellationToken);

        return cart;
    }


    public async Task<int> SetDefaultCart(int cartId,
                                          int buyerId,
                                          CancellationToken cancellationToken,
                                          IDbContextTransaction? transaction = null)
    {
        Cart? cartToSetDefault = await dbContext.Carts
                                                .SingleOrDefaultAsync(cart => cart.Id == cartId && cart.BuyerId == buyerId,
                                                                      cancellationToken);
        if (cartToSetDefault is null)
            throw new CartNotFoundException();

        if (cartToSetDefault.IsDefault)
            return cartToSetDefault.Id;

        Cart? currentDefaultCart = await dbContext.Carts
                                                  .SingleOrDefaultAsync(cart => cart.BuyerId == buyerId && cart.IsDefault,
                                                                        cancellationToken);

        IDbContextTransaction? currentTransaction = transaction;

        if (currentTransaction is null)
            currentTransaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (currentDefaultCart is not null)
            currentDefaultCart.IsDefault = false;

        cartToSetDefault.IsDefault = true;

        await dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is null)
            await currentTransaction.CommitAsync(cancellationToken);

        return cartToSetDefault.Id;
    }
}