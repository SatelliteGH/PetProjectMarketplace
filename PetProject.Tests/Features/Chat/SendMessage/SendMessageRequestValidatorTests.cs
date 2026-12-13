using FluentValidation.Results;
using PetProject.API.Features.Chat.SendMessage;

namespace PetProject.Tests.Features.Chat.SendMessage;

[TestFixture]
public sealed class SendMessageRequestValidatorTests
{
    private SendMessageRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new SendMessageRequestValidator();
    }


    [Test]
    public void Validate_WhenBodyIsValid_ReturnsSuccess()
    {
        // Arrange
        SendMessageRequest request = new("hello");

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    [Test]
    public void Validate_WhenBodyHasMaximumLength_ReturnsSuccess()
    {
        // Arrange
        SendMessageRequest request = new(new string('a', 2000));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
    }


    [TestCase("")]
    [TestCase("   ")]
    public void Validate_WhenBodyIsEmpty_ReturnsBodyError(string body)
    {
        // Arrange
        SendMessageRequest request = new(body);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Body"));
    }


    [Test]
    public void Validate_WhenBodyExceedsMaximumLength_ReturnsBodyError()
    {
        // Arrange
        SendMessageRequest request = new(new string('a', 2001));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Body"));
    }
}
