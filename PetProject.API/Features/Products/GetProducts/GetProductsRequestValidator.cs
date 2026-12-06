using FluentValidation;
using PetProject.API.Common.Pagination;

namespace PetProject.API.Features.Products.GetProducts;

public sealed class GetProductsRequestValidator : AbstractValidator<GetProductsRequest>
{
    public GetProductsRequestValidator()
    {
        RuleFor(request => request.CategoryId)
           .GreaterThan(0)
           .When(request => request.CategoryId.HasValue);

        RuleFor(request => request.MinPrice)
           .GreaterThanOrEqualTo(0)
           .When(request => request.MinPrice.HasValue);

        RuleFor(request => request.MaxPrice)
           .GreaterThanOrEqualTo(0)
           .When(request => request.MaxPrice.HasValue);

        RuleFor(request => request.SellerProfileId)
           .GreaterThan(0)
           .When(request => request.SellerProfileId.HasValue);

        RuleFor(request => request)
           .Must(request =>
                     !request.MinPrice.HasValue ||
                     !request.MaxPrice.HasValue ||
                     request.MinPrice.Value <= request.MaxPrice.Value)
           .WithMessage("MinPrice must be less than or equal to MaxPrice.");

        RuleFor(request => request.SortBy)
           .Must(sortBy => Enum.IsDefined(sortBy))
           .WithMessage("Unknown product sort field.");

        RuleFor(request => request.SortDirection)
           .Must(direction => Enum.IsDefined(direction))
           .WithMessage("Unknown sort direction.");

        RuleFor(request => request.Cursor)
           .NotEmpty()
           .MaximumLength(512)
           .When(request => request.Cursor is not null);

        RuleFor(request => request.Limit)
           .InclusiveBetween(1, CursorPagination.MaxLimit)
           .WithMessage($"Limit must be between 1 and {CursorPagination.MaxLimit}.");
    }
}
