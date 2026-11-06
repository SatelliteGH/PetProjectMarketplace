using FluentValidation;

namespace PetProject.API.Features.Carts.UpdateCartItem;

public sealed class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator()
    {
        RuleFor(request => request.Quantity)
           .GreaterThan(0);

        RuleFor(request => request.CartId)
           .GreaterThan(0)
           .When(request => request.CartId.HasValue);
    }
}
