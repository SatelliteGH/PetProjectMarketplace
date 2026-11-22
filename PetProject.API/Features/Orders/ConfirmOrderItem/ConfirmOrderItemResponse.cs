using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.ConfirmOrderItem;

public sealed record ConfirmOrderItemResponse(int OrderId,
                                              int OrderItemId,
                                              OrderStatus Status);
