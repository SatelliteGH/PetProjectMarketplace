using FluentValidation;

namespace PetProject.API.Features.Categories.CreateCategory;

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(request => request.Name)
           .NotEmpty()
           .MaximumLength(100);
    }
}