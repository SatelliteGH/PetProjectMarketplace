using FluentValidation;

namespace PetProject.API.Features.Orders.CreateOrder;

public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(r => r.CartId)
           .GreaterThan(0);

        RuleFor(r => r.ProductsInCartToAdd)
           .NotNull()
           .NotEmpty();

        RuleFor(r => r.OrderPaymentWay)
           .IsInEnum();

        RuleFor(r => r.DeliveryAddress)
           .NotEmpty()
           .MaximumLength(255);
    }
}