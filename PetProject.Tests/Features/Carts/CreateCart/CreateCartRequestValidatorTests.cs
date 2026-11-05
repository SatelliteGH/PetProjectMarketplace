using FluentValidation.Results;
using PetProject.API.Features.Carts.CreateCart;

namespace PetProject.Tests.Features.Carts.CreateCart;

[TestFixture]
public sealed class CreateCartRequestValidatorTests
{
    private CreateCartRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new CreateCartRequestValidator();
    }


    [Test]
    public void Validate_WhenRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        CreateCartRequest request = new("Main");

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
        CreateCartRequest request = new(name);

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
        CreateCartRequest request = new(new string('a', 101));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Exactly(1).Property("PropertyName").EqualTo("Name"));
    }
}
