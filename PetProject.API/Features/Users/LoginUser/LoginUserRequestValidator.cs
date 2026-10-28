using FluentValidation;

namespace PetProject.API.Features.Users.LoginUser;

public sealed class LoginUserRequestValidator : AbstractValidator<LoginUserRequest>
{
    public LoginUserRequestValidator()
    {
        RuleFor(request => request.Email)
           .NotEmpty()
           .EmailAddress()
           .MaximumLength(254);

        RuleFor(request => request.Password)
           .NotEmpty()
           .MaximumLength(128);
    }
}