using FluentValidation;

namespace PetProject.API.Features.Products.CreateProduct;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.Name)
           .NotEmpty()
           .MaximumLength(200);

        RuleFor(request => request.Description)
           .NotEmpty()
           .MaximumLength(4000);

        RuleFor(request => request.Price)
           .GreaterThanOrEqualTo(0);

        RuleFor(request => request.CategoryId)
           .GreaterThan(0);

        RuleFor(request => request.SellerProfileId)
           .GreaterThan(0);
    }
}