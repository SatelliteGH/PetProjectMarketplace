using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.GetOrders;

public sealed class GetOrdersHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<OrderResponse>> Handle(int buyerId, CancellationToken cancellationToken)
    {
        List<OrderWithItems> orders = await dbContext.Orders
                                                     .AsNoTracking()
                                                     .Where(order => order.BuyerId == buyerId)
                                                     .Select(OrderResponseProjection.ToOrderWithItems)
                                                     .ToListAsync(cancellationToken);

        return orders.OrderByDescending(order => order.OrderDate)
                     .ThenByDescending(order => order.Id)
                     .Select(OrderResponseProjection.ToResponse)
                     .ToList();
    }
}
