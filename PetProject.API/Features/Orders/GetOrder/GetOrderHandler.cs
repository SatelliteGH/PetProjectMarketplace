using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.GetOrder;

public sealed class GetOrderHandler(AppDbContext dbContext)
{
    public async Task<OrderResponse> Handle(int orderId, int buyerId, CancellationToken cancellationToken)
    {
        OrderWithItems? order = await dbContext.Orders
                                               .AsNoTracking()
                                               .Where(order => order.Id == orderId && order.BuyerId == buyerId)
                                               .Select(OrderResponseProjection.ToOrderWithItems)
                                               .SingleOrDefaultAsync(cancellationToken);

        return order is null ? throw new OrderNotFoundException() : OrderResponseProjection.ToResponse(order);
    }
}
