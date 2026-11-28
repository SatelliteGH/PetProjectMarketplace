using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Features.Orders.CancelOrderItem;
using PetProject.API.Features.Orders.Observability;
using PetProject.API.Features.Orders.Services;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.SellerCancelOrderItem;

public sealed class SellerCancelOrderItemHandler(AppDbContext dbContext,
                                                 IOrderItemCancellationService cancellationService)
{
    public async Task<CancelOrderItemResponse> Handle(int orderItemId,
                                                      int sellerId,
                                                      CancellationToken cancellationToken)
    {
        CancelableOrderItem? orderItem = await dbContext.OrderItems
                                                        .Where(oi => oi.Id == orderItemId &&
                                                                     oi.Product != null &&
                                                                     oi.Product.SellerProfileId == sellerId)
                                                        .Select(oi => new CancelableOrderItem(oi.Id,
                                                                                              oi.OrderId,
                                                                                              oi.Status,
                                                                                              oi.ProductId,
                                                                                              oi.Quantity))
                                                        .SingleOrDefaultAsync(cancellationToken);

        if (orderItem is null)
        {
            OrderMetrics.RecordOperationFailed(OrderMetrics.FailureReasons.OrderItemNotFound);
            throw new OrderItemNotFoundException();
        }

        OrderStatus status = await cancellationService.CancelAsync(orderItem, cancellationToken);

        return new CancelOrderItemResponse(orderItem.OrderId, orderItem.Id, status);
    }
}
