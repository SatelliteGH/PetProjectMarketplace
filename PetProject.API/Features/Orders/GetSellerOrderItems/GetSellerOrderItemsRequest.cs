using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed record GetSellerOrderItemsRequest(OrderStatus? Status = null,
                                                string? Cursor = null,
                                                int Limit = CursorPagination.DefaultLimit);
