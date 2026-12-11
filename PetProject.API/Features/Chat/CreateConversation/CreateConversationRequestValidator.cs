using FluentValidation;

namespace PetProject.API.Features.Chat.CreateConversation;

public sealed class CreateConversationRequestValidator : AbstractValidator<CreateConversationRequest>
{
    public CreateConversationRequestValidator()
    {
        RuleFor(request => request.SellerProfileId)
           .GreaterThan(0);
    }
}
