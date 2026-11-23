using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetOrders;

internal sealed record OrderWithItems(int Id,
                                      string DeliveryAddress,
                                      OrderPaymentWay PaymentWay,
                                      DateTimeOffset OrderDate,
                                      ICollection<OrderItemResponse> Items);
