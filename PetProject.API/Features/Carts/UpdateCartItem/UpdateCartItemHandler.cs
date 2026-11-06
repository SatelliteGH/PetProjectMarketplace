using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.UpdateCartItem;

public sealed class UpdateCartItemHandler(AppDbContext dbContext)
{
    public async Task Handle(int buyerId,
                             int cartId,
                             int productId,
                             UpdateCartItemRequest request,
                             CancellationToken cancellationToken)
    {
        CartItem? cartItem = await dbContext.CartItems
                                            .Include(item => item.Cart)
                                            .SingleOrDefaultAsync(item => item.CartId == cartId && item.ProductId == productId,
                                                                  cancellationToken);

        if (cartItem is null || cartItem.Cart.BuyerId != buyerId)
            throw new CartItemNotFoundException();

        Product? product = await dbContext.Products
                                          .AsNoTracking()
                                          .SingleOrDefaultAsync(product => product.Id == productId, cancellationToken);

        if (product is null)
            throw new ProductNotFoundException();

        if (product.Stock < request.Quantity)
            throw new ProductInsufficientStockException(product.Stock, request.Quantity);

        int targetCartId = request.CartId ?? cartId;

        if (targetCartId == cartId)
        {
            cartItem.Quantity = request.Quantity;
        }
        else
        {
            bool targetCartExists = await dbContext.Carts
                                                   .AnyAsync(cart => cart.Id == targetCartId && cart.BuyerId == buyerId,
                                                             cancellationToken);

            if (!targetCartExists)
                throw new CartNotFoundException();

            bool itemAlreadyInTargetCart = await dbContext.CartItems
                                                          .AnyAsync(item => item.CartId == targetCartId && item.ProductId == productId,
                                                                    cancellationToken);

            if (itemAlreadyInTargetCart)
                throw new CartItemAlreadyExistsException();

            // (CartId, ProductId) is the primary key, so the key cannot be changed in place.
            dbContext.CartItems.Remove(cartItem);

            await dbContext.CartItems.AddAsync(new CartItem
            {
                CartId = targetCartId,
                ProductId = productId,
                Quantity = request.Quantity
            }, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
