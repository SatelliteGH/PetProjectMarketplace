using System.Linq.Expressions;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetOrders;

internal static class OrderResponseProjection
{
    public static readonly Expression<Func<Order, OrderWithItems>> ToOrderWithItems =
        order => new OrderWithItems(order.Id,
                                    order.DeliveryAddress,
                                    order.PaymentWay,
                                    order.OrderDate,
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


    public static OrderResponse ToResponse(OrderWithItems order)
    {
        return new OrderResponse(order.Id,
                                 order.DeliveryAddress,
                                 order.PaymentWay,
                                 order.OrderDate,
                                 order.Items.Sum(item => item.TotalPrice),
                                 order.Items);
    }
}
