using FluentValidation.Results;
using PetProject.API.Features.Products.CreateProduct;

namespace PetProject.Tests.Features.Products.CreateProduct;

[TestFixture]
public sealed class CreateProductRequestValidatorTests
{
    private CreateProductRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new CreateProductRequestValidator();
    }


    [Test]
    public void Validate_WhenRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        CreateProductRequest request = new("Gaming Mouse", "Wireless gaming mouse", 99.99m, 1, 1);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    [TestCase("")]
    [TestCase("   ")]
    public void Validate_WhenNameIsEmpty_ReturnsNameError(string name)
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(name: name);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "Name"));
    }


    [Test]
    public void Validate_WhenNameExceedsMaximumLength_ReturnsNameError()
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(name: new string('a', 201));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "Name"));
    }


    [Test]
    public void Validate_WhenDescriptionExceedsMaximumLength_ReturnsDescriptionError()
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(description: new string('a', 4001));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "Description"));
    }


    [TestCase(-0.01)]
    [TestCase(-100)]
    public void Validate_WhenPriceIsNegative_ReturnsPriceError(double price)
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(price: (decimal)price);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "Price"));
    }


    [Test]
    public void Validate_WhenPriceIsZero_ReturnsNoPriceError()
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(price: 0m);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.None.Matches<ValidationFailure>(error => error.PropertyName == "Price"));
    }


    [TestCase(0)]
    [TestCase(-1)]
    public void Validate_WhenCategoryIdIsInvalid_ReturnsCategoryIdError(int categoryId)
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(categoryId: categoryId);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "CategoryId"));
    }


    [TestCase(0)]
    [TestCase(-1)]
    public void Validate_WhenSellerProfileIdIsInvalid_ReturnsSellerProfileIdError(int sellerProfileId)
    {
        // Arrange
        CreateProductRequest request = CreateValidRequest(sellerProfileId: sellerProfileId);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.Errors, Has.Exactly(1).Matches<ValidationFailure>(error => error.PropertyName == "SellerProfileId"));
    }


    private static CreateProductRequest CreateValidRequest(string name = "Gaming Mouse",
                                                           string description = "Wireless gaming mouse",
                                                           decimal price = 99.99m,
                                                           int categoryId = 1,
                                                           int sellerProfileId = 1)
    {
        return new CreateProductRequest(name,
                                        description,
                                        price,
                                        categoryId,
                                        sellerProfileId);
    }
}