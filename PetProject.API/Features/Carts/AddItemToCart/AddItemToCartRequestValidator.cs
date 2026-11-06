using FluentValidation;

namespace PetProject.API.Features.Carts.AddItemToCart;

public sealed class AddItemToCartRequestValidator : AbstractValidator<AddItemToCartRequest>
{
    public AddItemToCartRequestValidator()
    {
        RuleFor(request => request.ProductId)
           .GreaterThan(0);

        RuleFor(request => request.CartId)
           .GreaterThan(0)
           .When(request => request.CartId.HasValue);

        RuleFor(request => request.Quantity).
            GreaterThan(0);
    }
}