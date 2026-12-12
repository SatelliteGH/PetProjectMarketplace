using FluentValidation.Results;
using PetProject.API.Features.Users.UpdateDisplayName;

namespace PetProject.Tests.Features.Users.UpdateDisplayName;

[TestFixture]
public sealed class UpdateDisplayNameRequestValidatorTests
{
    private UpdateDisplayNameRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new UpdateDisplayNameRequestValidator();
    }


    [Test]
    public void Validate_WhenDisplayNameIsValid_ReturnsSuccess()
    {
        // Arrange
        UpdateDisplayNameRequest request = new("New Name");

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    [TestCase("")]
    [TestCase("   ")]
    public void Validate_WhenDisplayNameIsEmpty_ReturnsDisplayNameError(string displayName)
    {
        // Arrange
        UpdateDisplayNameRequest request = new(displayName);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("DisplayName"));
    }


    [Test]
    public void Validate_WhenDisplayNameExceedsMaximumLength_ReturnsDisplayNameError()
    {
        // Arrange
        UpdateDisplayNameRequest request = new(new string('a', 51));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("DisplayName"));
    }
}
