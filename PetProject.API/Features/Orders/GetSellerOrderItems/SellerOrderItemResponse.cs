using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed record SellerOrderItemResponse(int OrderItemId,
                                             int OrderId,
                                             int? ProductId,
                                             string? ProductName,
                                             int Quantity,
                                             decimal? UnitPrice,
                                             decimal TotalPrice,
                                             OrderStatus Status,
                                             DateTimeOffset OrderDate,
                                             string DeliveryAddress,
                                             OrderPaymentWay PaymentWay);