using System.Linq.Expressions;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetOrders;

public static class OrderResponseProjection
{
    public static readonly Expression<Func<Order, OrderResponse>> ToResponse =
        order => new OrderResponse(order.Id,
                                   order.DeliveryAddress,
                                   order.PaymentWay,
                                   order.OrderDate,
                                   order.Items.Sum(item => item.UnitPrice * item.Quantity),
                                   order.Items
                                        .OrderBy(item => item.Id)
                                        .Select(item => new OrderItemResponse(item.Id,
                                                                              item.ProductId,
                                                                              item.ProductName,
                                                                              item.UnitPrice,
                                                                              item.Quantity,
                                                                              item.UnitPrice * item.Quantity,
                                                                              item.Status))
                                        .ToList());
}
