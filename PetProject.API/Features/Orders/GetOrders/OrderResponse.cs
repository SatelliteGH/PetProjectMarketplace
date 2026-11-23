using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetOrders;

public sealed record OrderResponse(int Id,
                                   string DeliveryAddress,
                                   OrderPaymentWay PaymentWay,
                                   DateTimeOffset OrderDate,
                                   decimal TotalPrice,
                                   ICollection<OrderItemResponse> Items);
