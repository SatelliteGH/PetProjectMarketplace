using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.Services;

public sealed record CancelableOrderItem(int Id,
                                         int OrderId,
                                         OrderStatus Status,
                                         int? ProductId,
                                         int Quantity);
