using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Carts;
using PetProject.API.Features.Carts.GetCart;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Carts.GetCarts;

public sealed class GetCartsHandler(AppDbContext dbContext)
{
    public async Task<ICollection<GetCartResponse>> Handle(int userId, CancellationToken cancellationToken)
    {
        return await dbContext.Carts
                              .AsNoTracking()
                              .Where(cart => cart.BuyerId == userId)
                              .Select(cart => new GetCartResponse(cart.Id,
                                                                  cart.Name,
                                                                  cart.IsDefault,
                                                                  cart.Items.Select(item => new CartItemResponse(item.ProductId,
                                                                                                                 item.Product.Name,
                                                                                                                 item.Product.Price,
                                                                                                                 item.Quantity,
                                                                                                                 item.Product.IsPublished && !item.Product.IsDeleted)).ToList()))
                              .ToListAsync(cancellationToken);
    }
}