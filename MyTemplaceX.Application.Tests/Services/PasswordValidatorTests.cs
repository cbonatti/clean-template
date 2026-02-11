using FluentAssertions;
using MyTemplaceX.Application.Services.Auths.Helpers;

namespace MyTemplaceX.Application.Tests.Services;

public class PasswordValidatorTests
{
    [Fact]
    public void Validate_WhenPasswordIsValid_Passes()
    {
        // Arrange
        string password = "ValidPass1";
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenPasswordIsNullOrWhiteSpace_ThrowsArgumentException(string? password)
    {
        // Arrange
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password!, minimumLength);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*at least 8 characters long*");
    }

    [Fact]
    public void Validate_WhenPasswordTooShort_ThrowsArgumentException()
    {
        // Arrange
        string password = "Short1";
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*at least 8 characters long*");
    }

    [Fact]
    public void Validate_WhenPasswordAllLowercase_ThrowsArgumentException()
    {
        // Arrange
        string password = "alllowercase1";
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*both lower and upper case*");
    }

    [Fact]
    public void Validate_WhenPasswordAllUppercase_ThrowsArgumentException()
    {
        // Arrange
        string password = "ALLUPPERCASE1";
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*both lower and upper case*");
    }

    [Fact]
    public void Validate_WhenPasswordHasNoDigit_ThrowsArgumentException()
    {
        // Arrange
        string password = "NoDigitsHere";
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*at least one number*");
    }

    [Theory]
    [InlineData("Abcdefg1")]
    [InlineData("paSSword2")]
    [InlineData("MyP4ssword")]
    public void Validate_WhenPasswordMeetsAllRequirements_Passes(string password)
    {
        // Arrange
        int minimumLength = 8;

        // Act
        Action act = () => PasswordValidator.Validate(password, minimumLength);

        // Assert
        act.Should().NotThrow();
    }
}
