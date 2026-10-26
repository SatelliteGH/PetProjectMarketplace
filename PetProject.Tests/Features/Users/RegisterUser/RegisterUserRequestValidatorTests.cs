using FluentValidation.Results;
using PetProject.API.Domain.Users;
using PetProject.API.Features.Users.RegisterUser;

namespace PetProject.Tests.Features.Users.RegisterUser;

[TestFixture]
public sealed class RegisterUserRequestValidatorTests
{
    private RegisterUserRequestValidator _validator = null!;


    [SetUp]
    public void SetUp()
    {
        _validator = new RegisterUserRequestValidator();
    }


    [Test]
    public void Validate_WhenBuyerRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        RegisterUserRequest request = CreateValidBuyerRequest();

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    [Test]
    public void Validate_WhenSellerRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        RegisterUserRequest request = CreateValidSellerRequest();

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    [TestCase("")]
    [TestCase("   ")]
    [TestCase("not-an-email")]
    public void Validate_WhenEmailIsInvalid_ReturnsEmailError(string email)
    {
        // Arrange
        RegisterUserRequest request = CreateValidBuyerRequest(email: email);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Email"));
    }


    [Test]
    public void Validate_WhenEmailExceedsMaximumLength_ReturnsEmailError()
    {
        // Arrange
        string email = $"{new string('a', 250)}@example.com";
        RegisterUserRequest request = CreateValidBuyerRequest(email: email);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Email"));
    }


    [TestCase("")]
    [TestCase("1234567")]
    public void Validate_WhenPasswordIsTooShort_ReturnsPasswordError(string password)
    {
        // Arrange
        RegisterUserRequest request = CreateValidBuyerRequest(password: password);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Password"));
    }


    [Test]
    public void Validate_WhenPasswordExceedsMaximumLength_ReturnsPasswordError()
    {
        // Arrange
        RegisterUserRequest request = CreateValidBuyerRequest(password: new string('a', 129));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("Password"));
    }


    [Test]
    public void Validate_WhenTypeIsAdmin_ReturnsTypeError()
    {
        // Arrange
        RegisterUserRequest request = new(
            "admin@example.com",
            "password123",
            UserType.Admin,
            null);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Exactly(1).Property("PropertyName").EqualTo("Type"));
    }


    [TestCase("")]
    [TestCase("   ")]
    public void Validate_WhenSellerStoreNameIsEmpty_ReturnsStoreNameError(string storeName)
    {
        // Arrange
        RegisterUserRequest request = CreateValidSellerRequest(storeName: storeName);

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("StoreName"));
    }


    [Test]
    public void Validate_WhenSellerStoreNameExceedsMaximumLength_ReturnsStoreNameError()
    {
        // Arrange
        RegisterUserRequest request = CreateValidSellerRequest(storeName: new string('a', 101));

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Has.Some.Property("PropertyName").EqualTo("StoreName"));
    }


    [Test]
    public void Validate_WhenBuyerStoreNameIsEmpty_ReturnsSuccess()
    {
        // Arrange
        RegisterUserRequest request = CreateValidBuyerRequest(storeName: "");

        // Act
        ValidationResult result = _validator.Validate(request);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }


    private static RegisterUserRequest CreateValidBuyerRequest(
        string email = "buyer@example.com",
        string password = "password123",
        string? storeName = null)
    {
        return new RegisterUserRequest(
            email,
            password,
            UserType.Buyer,
            storeName);
    }


    private static RegisterUserRequest CreateValidSellerRequest(
        string email = "seller@example.com",
        string password = "password123",
        string? storeName = "Best Store")
    {
        return new RegisterUserRequest(
            email,
            password,
            UserType.Seller,
            storeName);
    }
}
