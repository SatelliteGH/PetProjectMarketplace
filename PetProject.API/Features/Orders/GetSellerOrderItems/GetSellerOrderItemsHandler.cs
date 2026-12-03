using Microsoft.EntityFrameworkCore;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Exceptions;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed class GetSellerOrderItemsHandler(AppDbContext dbContext)
{
    public async Task<CursorPage<SellerOrderItemResponse>> Handle(int sellerId,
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

        if (request.Cursor is not null)
        {
            if (!CursorCodec.TryDecode(request.Cursor, out SellerOrderItemCursor? cursor) || cursor is null)
                throw new InvalidCursorException();

            orderItems = orderItems.Where(oi => oi.Order.OrderDate < cursor.OrderDate ||
                                                (oi.Order.OrderDate == cursor.OrderDate && oi.Id < cursor.OrderItemId));
        }

        IQueryable<SellerOrderItemResponse> responses =
            orderItems.OrderByDescending(oi => oi.Order.OrderDate)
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
                                                                 oi.Order.PaymentWay));

        return await responses.ToCursorPageAsync(request.Limit,
                                                 response => CursorCodec.Encode(new SellerOrderItemCursor(response.OrderDate,
                                                                                                          response.OrderItemId)),
                                                 cancellationToken);
    }


    private sealed record SellerOrderItemCursor(DateTimeOffset OrderDate, int OrderItemId);
}