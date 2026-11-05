using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.GetCart;

public sealed class GetCartHandler(AppDbContext dbContext)
{
    public async Task<GetCartResponse> Handle(int cartId, int userId, CancellationToken cancellationToken)
    {
        Cart? cart = await dbContext.Carts
                                    .AsNoTracking()
                                    .Include(cart => cart.Items)
                                    .ThenInclude(item => item.Product)
                                    .SingleOrDefaultAsync(cart => cart.Id == cartId && cart.BuyerId == userId,
                                                          cancellationToken: cancellationToken);


        if (cart is null)
            throw new CartNotFoundException();

        ICollection<CartItemResponse> cartItems = cart.Items
                                                      .Select(item => new CartItemResponse(item.ProductId,
                                                                                           item.Product.Name,
                                                                                           item.Product.Price,
                                                                                           item.Quantity,
                                                                                           item.Product is { IsPublished: true, IsDeleted: false }))
                                                      .ToList();

        return new GetCartResponse(cart.Id, cart.Name, cart.IsDefault, cartItems);
    }
}