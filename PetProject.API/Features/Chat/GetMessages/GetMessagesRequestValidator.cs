using FluentValidation;
using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Chat.GetMessages;

public sealed class GetMessagesRequestValidator : AbstractValidator<GetMessagesRequest>
{
    public GetMessagesRequestValidator()
    {
        RuleFor(request => request.Cursor)
           .NotEmpty()
           .MaximumLength(512)
           .When(request => request.Cursor is not null);

        RuleFor(request => request.Limit)
           .InclusiveBetween(1, CursorPagination.MaxLimit)
           .WithMessage($"Limit must be between 1 and {CursorPagination.MaxLimit}.");
    }
}
