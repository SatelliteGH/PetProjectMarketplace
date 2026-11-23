using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.Services;

public interface IOrderItemCancellationService
{
    /// <summary>
    /// Moves a pending order item to <see cref="OrderStatus.Cancelled"/> and returns its reserved stock once.
    /// </summary>
    Task<OrderStatus> CancelAsync(CancelableOrderItem orderItem, CancellationToken cancellationToken);
}
