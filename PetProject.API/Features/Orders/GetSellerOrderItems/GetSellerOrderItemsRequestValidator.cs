using FluentValidation;
using PetProject.API.Common.Pagination;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed class GetSellerOrderItemsRequestValidator : AbstractValidator<GetSellerOrderItemsRequest>
{
    public GetSellerOrderItemsRequestValidator()
    {
        RuleFor(request => request.Status)
           .Must(status => !status.HasValue || Enum.IsDefined(status.Value))
           .WithMessage("Unknown order status.");

        RuleFor(request => request.Cursor)
           .NotEmpty()
           .MaximumLength(512)
           .When(request => request.Cursor is not null);

        RuleFor(request => request.Limit)
           .InclusiveBetween(1, CursorPagination.MaxLimit)
           .WithMessage($"Limit must be between 1 and {CursorPagination.MaxLimit}.");
    }
}
