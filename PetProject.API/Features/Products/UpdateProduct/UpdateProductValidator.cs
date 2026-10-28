using FluentValidation;
using PetProject.API.Features.Products.UpdateProduct;

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductValidator()
    {
        RuleFor(request => request.Name)
           .NotEmpty()
           .MaximumLength(200)
           .When(request => request.Name is not null);

        RuleFor(request => request.Description)
           .NotEmpty()
           .MaximumLength(4000)
           .When(request => request.Description is not null);

        RuleFor(request => request.Price)
           .GreaterThanOrEqualTo(0)
           .When(request => request.Price.HasValue);

        RuleFor(request => request.CategoryId)
           .GreaterThan(0)
           .When(request => request.CategoryId.HasValue);

        RuleFor(request => request)
           .Must(request =>
                     request.Name is not null ||
                     request.Description is not null ||
                     request.Price.HasValue ||
                     request.CategoryId.HasValue)
           .WithMessage("At least one field must be provided.");
    }
}