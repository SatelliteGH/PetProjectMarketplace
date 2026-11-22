using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed class GetSellerOrderItemsHandler(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<SellerOrderItemResponse>> Handle(int sellerId,
                                                                     GetSellerOrderItemsRequest request,
                                                                     CancellationToken cancellationToken)
    {
        bool sellerExists = await dbContext.SellerProfiles
                                           .AnyAsync(profile => profile.UserId == sellerId, cancellationToken);

        if (!sellerExists)
            throw new SellerProfileNotFoundException();

        IQueryable<OrderItem> orderItems = dbContext.OrderItems
                                                    .AsNoTracking()
                                                    .Where(oi => oi.Product != null && oi.Product.SellerProfileId == sellerId);

        if (request.Status.HasValue)
        {
            orderItems = orderItems.Where(oi => oi.Status == request.Status);
        }

        List<SellerOrderItemResponse> responses =
            await orderItems.OrderByDescending(oi => oi.Order.OrderDate)
                            .ThenByDescending(oi => oi.Id)
                            .Select(oi => new SellerOrderItemResponse(oi.Id,
                                                                      oi.OrderId,
                                                                      oi.ProductId,
                                                                      oi.ProductName,
                                                                      oi.Quantity,
                                                                      oi.UnitPrice,
                                                                      oi.UnitPrice * oi.Quantity,
                                                                      oi.Status,
                                                                      oi.Order.OrderDate,
                                                                      oi.Order.DeliveryAddress,
                                                                      oi.Order.PaymentWay))
                            .ToListAsync(cancellationToken);


        return responses;
    }
}