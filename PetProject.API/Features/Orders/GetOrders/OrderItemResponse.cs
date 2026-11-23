using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetOrders;

public sealed record OrderItemResponse(int Id,
                                       int? ProductId,
                                       string ProductName,
                                       decimal UnitPrice,
                                       int Quantity,
                                       decimal TotalPrice,
                                       OrderStatus Status);
