using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed record GetSellerOrderItemsRequest(OrderStatus? Status = null);
