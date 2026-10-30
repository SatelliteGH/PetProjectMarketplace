using FluentValidation;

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
    }
}