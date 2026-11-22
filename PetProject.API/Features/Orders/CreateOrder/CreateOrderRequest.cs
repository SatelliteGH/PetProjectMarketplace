using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.CreateOrder;

public record CreateOrderRequest(int CartId,
                                 List<int> ProductsInCartToAdd,
                                 OrderPaymentWay OrderPaymentWay,
                                 string DeliveryAddress);