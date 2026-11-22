using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.ConfirmOrderItem;

public sealed class ConfirmOrderItemHandler(AppDbContext dbContext)
{
    public async Task<ConfirmOrderItemResponse> Handle(int orderItemId,
                                                       int sellerId,
                                                       CancellationToken cancellationToken)
    {
        OrderItem? orderItem = await dbContext.OrderItems
                                              .Where(oi => oi.Id == orderItemId &&
                                                           oi.Product != null &&
                                                           oi.Product.SellerProfileId == sellerId)
                                              .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
            throw new OrderItemNotFoundException();

        if (orderItem.Status is OrderStatus.Confirmed)
        {
            return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, orderItem.Status);
        }

        if (orderItem.Status != OrderStatus.Pending)
        {
            throw new InvalidOrderItemStatusTransitionException(orderItem.Status, OrderStatus.Confirmed);
        }

        orderItem.Status = OrderStatus.Confirmed;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, orderItem.Status);
    }
}