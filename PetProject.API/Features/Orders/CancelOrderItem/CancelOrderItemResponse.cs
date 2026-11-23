using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.CancelOrderItem;

public sealed record CancelOrderItemResponse(int OrderId,
                                             int OrderItemId,
                                             OrderStatus Status);
