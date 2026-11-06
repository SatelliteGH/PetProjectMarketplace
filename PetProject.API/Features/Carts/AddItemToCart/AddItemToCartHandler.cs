using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Features.Carts.Services;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.AddItemToCart;

public sealed class AddItemToCartHandler(AppDbContext dbContext, CartService cartService)
{
    public async Task Handle(int buyerId, AddItemToCartRequest request, CancellationToken cancellationToken)
    {
        Product? product = await dbContext.Products
                                          .AsNoTracking()
                                          .SingleOrDefaultAsync(p => p.Id == request.ProductId && p.IsPublished && !p.IsDeleted,
                                                                cancellationToken);

        if (product is null)
            throw new ProductNotFoundException();

        await using IDbContextTransaction transaction = await dbContext.Database
                                                                       .BeginTransactionAsync(cancellationToken);

        int cartId = await ResolveCartId(buyerId, request.CartId, transaction, cancellationToken);

        CartItem? cartItem = await dbContext.CartItems
                                            .SingleOrDefaultAsync(item => item.CartId == cartId && item.ProductId == product.Id,
                                                                  cancellationToken);

        int existingQuantity = cartItem?.Quantity ?? 0;

        if (product.Stock < request.Quantity + existingQuantity)
            throw new ProductInsufficientStockException(product.Stock, request.Quantity);

        if (cartItem is not null)
        {
            cartItem.Quantity += request.Quantity;
        }
        else
        {
            cartItem = new CartItem
            {
                CartId = cartId,
                ProductId = product.Id,
                Quantity = request.Quantity
            };

            await dbContext.CartItems.AddAsync(cartItem, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }


    private async Task<int> ResolveCartId(int buyerId,
                                          int? requestedCartId,
                                          IDbContextTransaction transaction,
                                          CancellationToken cancellationToken)
    {
        if (requestedCartId.HasValue)
        {
            bool cartExists = await dbContext.Carts
                                             .AnyAsync(cart => cart.Id == requestedCartId.Value && cart.BuyerId == buyerId,
                                                       cancellationToken);

            if (!cartExists)
                throw new CartNotFoundException();

            return requestedCartId.Value;
        }

        Cart? defaultCart = await dbContext.Carts
                                           .SingleOrDefaultAsync(cart => cart.BuyerId == buyerId && cart.IsDefault,
                                                                 cancellationToken);

        if (defaultCart is not null)
            return defaultCart.Id;

        Cart cart = await cartService.CreateCart(buyerId, "Default", true, cancellationToken, transaction);
        return cart.Id;
    }
}
