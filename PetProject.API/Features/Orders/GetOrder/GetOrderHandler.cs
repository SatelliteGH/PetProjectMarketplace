using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Features.Orders.GetOrders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.GetOrder;

public sealed class GetOrderHandler(AppDbContext dbContext)
{
    public async Task<OrderResponse> Handle(int orderId, int buyerId, CancellationToken cancellationToken)
    {
        OrderResponse? order = await dbContext.Orders
                                              .AsNoTracking()
                                              .Where(order => order.Id == orderId && order.BuyerId == buyerId)
                                              .Select(OrderResponseProjection.ToResponse)
                                              .SingleOrDefaultAsync(cancellationToken);

        return order ?? throw new OrderNotFoundException();
    }
}
