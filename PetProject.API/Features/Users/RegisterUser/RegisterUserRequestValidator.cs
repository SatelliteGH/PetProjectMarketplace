using FluentValidation;
using PetProject.API.Domain.Users;

namespace PetProject.API.Features.Users.RegisterUser;

public sealed class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserRequestValidator()
    {
        RuleFor(request => request.Email)
           .NotEmpty()
           .EmailAddress()
           .MaximumLength(254);

        RuleFor(request => request.Password)
           .NotEmpty()
           .MinimumLength(8)
           .MaximumLength(128);

        RuleFor(request => request.Role)
           .Must(role =>
                     string.Equals(role?.Trim(), "Buyer", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(role?.Trim(), "Seller", StringComparison.OrdinalIgnoreCase))
           .WithMessage("Only Buyer and Seller accounts can be registered.");

        RuleFor(request => request.StoreName)
           .NotEmpty()
           .MaximumLength(100)
           .When(request => string.Equals(request.Role?.Trim(), "Seller", StringComparison.OrdinalIgnoreCase));
    }
}