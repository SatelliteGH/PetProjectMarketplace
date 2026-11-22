using FluentValidation;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Features.Orders.GetSellerOrderItems;

public sealed class GetSellerOrderItemsRequestValidator : AbstractValidator<GetSellerOrderItemsRequest>
{
    public GetSellerOrderItemsRequestValidator()
    {
        RuleFor(request => request.Status)
           .Must(status => !status.HasValue || Enum.IsDefined(status.Value))
           .WithMessage("Unknown order status.");
    }
}
