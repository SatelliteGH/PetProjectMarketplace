using FluentValidation.Results;
using PetProject.API.Features.Categories.CreateCategory;

namespace PetProject.Tests.Features.Categories.CreateCategory;

[TestFixture]
public sealed class CreateCategoryRequestValidatorTests
{
    private CreateCategoryRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new CreateCategoryRequestValidator();
    }


    [Test]
    public void Validate_WhenRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        CreateCategoryRequest request = new("Electronics");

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
        CreateCategoryRequest request = new(name);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Exactly(1).Property("PropertyName").EqualTo("Name"));
    }


    [Test]
    public void Validate_WhenNameExceedsMaximumLength_ReturnsNameError()
    {
        // Arrange
        CreateCategoryRequest request = new(new string('a', 101));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Exactly(1).Property("PropertyName").EqualTo("Name"));
    }
}