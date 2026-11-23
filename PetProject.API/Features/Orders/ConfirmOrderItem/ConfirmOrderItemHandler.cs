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
                                              .AsNoTracking()
                                              .Where(oi => oi.Id == orderItemId &&
                                                           oi.Product != null &&
                                                           oi.Product.SellerProfileId == sellerId)
                                              .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
            throw new OrderItemNotFoundException();

        if (orderItem.Status == OrderStatus.Confirmed)
            return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, orderItem.Status);

        if (orderItem.Status != OrderStatus.Pending)
            throw new InvalidOrderItemStatusTransitionException(orderItem.Status, OrderStatus.Confirmed);

        int affectedRows = await dbContext.OrderItems
                                          .Where(oi => oi.Id == orderItemId && oi.Status == OrderStatus.Pending)
                                          .ExecuteUpdateAsync(setters => setters.SetProperty(oi => oi.Status,
                                                                                             OrderStatus.Confirmed),
                                                              cancellationToken);

        if (affectedRows == 0)
        {
            OrderStatus currentStatus = await dbContext.OrderItems
                                                       .Where(oi => oi.Id == orderItemId)
                                                       .Select(oi => oi.Status)
                                                       .SingleAsync(cancellationToken);

            if (currentStatus != OrderStatus.Confirmed)
                throw new InvalidOrderItemStatusTransitionException(currentStatus, OrderStatus.Confirmed);
        }


        return new ConfirmOrderItemResponse(orderItem.OrderId, orderItem.Id, OrderStatus.Confirmed);
    }
}