using PetProject.API.Features.Products.GetProducts;

namespace PetProject.Tests.Features.Products.GetProducts;

[TestFixture]
public sealed class GetProductsRequestValidatorTests
{
    private GetProductsRequestValidator _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new GetProductsRequestValidator();
    }

    [Test]
    public async Task Validate_WhenAllFiltersAreMissing_IsValid()
    {
        GetProductsRequest request = new(null, null, null);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public async Task Validate_WhenCategoryIdIsZero_IsInvalid()
    {
        GetProductsRequest request = new(0, null, null);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [TestCase(-1)]
    [TestCase(-100)]
    public async Task Validate_WhenMinPriceIsNegative_IsInvalid(decimal minPrice)
    {
        GetProductsRequest request = new(null, minPrice, null);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [TestCase(-1)]
    [TestCase(-100)]
    public async Task Validate_WhenMaxPriceIsNegative_IsInvalid(decimal maxPrice)
    {
        GetProductsRequest request = new(null, null, maxPrice);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenMinPriceExceedsMaxPrice_IsInvalid()
    {
        GetProductsRequest request = new(null, 100m, 50m);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenMinPriceEqualsMaxPrice_IsValid()
    {
        GetProductsRequest request = new(null, 50m, 50m);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public async Task Validate_WhenAllFiltersAreValid_IsValid()
    {
        GetProductsRequest request = new(1, 10m, 100m);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.True);
    }
}
