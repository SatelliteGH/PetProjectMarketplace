using FluentValidation;

namespace PetProject.API.Features.Chat.SendMessage;

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(request => request.Body)
           .NotEmpty()
           .MaximumLength(2000);
    }
}
