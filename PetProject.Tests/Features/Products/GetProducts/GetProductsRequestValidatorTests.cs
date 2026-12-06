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

    [Test]
    public async Task Validate_WhenSortByIsUnknown_IsInvalid()
    {
        GetProductsRequest request = new(SortBy: (ProductSortField)999);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenSortDirectionIsUnknown_IsInvalid()
    {
        GetProductsRequest request = new(SortDirection: (SortDirection)999);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(101)]
    public async Task Validate_WhenLimitIsOutOfRange_IsInvalid(int limit)
    {
        GetProductsRequest request = new(Limit: limit);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenCursorIsEmpty_IsInvalid()
    {
        GetProductsRequest request = new(Cursor: string.Empty);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenCursorIsTooLong_IsInvalid()
    {
        GetProductsRequest request = new(Cursor: new string('a', 513));

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public async Task Validate_WhenSortAndPaginationAreValid_IsValid()
    {
        GetProductsRequest request = new(SortBy: ProductSortField.Price,
                                        SortDirection: SortDirection.Asc,
                                        Cursor: "cursor",
                                        Limit: 50);

        FluentValidation.Results.ValidationResult result =
            await _sut.ValidateAsync(request);

        Assert.That(result.IsValid, Is.True);
    }
}
