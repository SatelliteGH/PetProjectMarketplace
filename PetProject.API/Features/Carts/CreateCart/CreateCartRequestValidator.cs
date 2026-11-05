using FluentValidation;

namespace PetProject.API.Features.Carts.CreateCart;

public sealed class CreateCartRequestValidator : AbstractValidator<CreateCartRequest>
{
    public CreateCartRequestValidator()
    {
        RuleFor(request => request.Name)
           .NotEmpty()
           .MaximumLength(100);
    }
}
