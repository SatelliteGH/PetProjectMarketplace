using FluentValidation;

namespace PetProject.API.Features.Users.UpdateDisplayName;

public sealed class UpdateDisplayNameRequestValidator : AbstractValidator<UpdateDisplayNameRequest>
{
    public UpdateDisplayNameRequestValidator()
    {
        RuleFor(request => request.DisplayName)
           .NotEmpty()
           .MaximumLength(50);
    }
}
