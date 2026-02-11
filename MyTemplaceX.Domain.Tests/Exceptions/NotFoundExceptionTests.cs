using FluentAssertions;
using MyTemplaceX.Domain.Exceptions;

namespace MyTemplaceX.Domain.Tests.Exceptions;

public class NotFoundExceptionTests
{
    #region Constructor with message

    [Fact]
    public void Constructor_WithMessage_SetsMessage()
    {
        // Arrange
        string message = "Resource not found";

        // Act
        NotFoundException exception = new(message);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyMessage_SetsEmptyMessage()
    {
        // Arrange
        string message = string.Empty;

        // Act
        NotFoundException exception = new(message);

        // Assert
        exception.Message.Should().Be(string.Empty);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullMessage_SetsNullMessage()
    {
        // Arrange
        string? message = null;

        // Act
        NotFoundException exception = new(message!);

        // Assert
        exception.Message.Should().Contain("NotFoundException");
        exception.InnerException.Should().BeNull();
    }

    #endregion

    #region Constructor with message and inner exception

    [Fact]
    public void Constructor_WithMessageAndInnerException_SetsBoth()
    {
        // Arrange
        string message = "Resource not found";
        Exception innerException = new InvalidOperationException("Inner error");

        // Act
        NotFoundException exception = new(message, innerException);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().Be(innerException);
    }

    [Fact]
    public void Constructor_WithMessageAndNullInnerException_SetsMessageOnly()
    {
        // Arrange
        string message = "Resource not found";

        // Act
        NotFoundException exception = new(message, null!);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyMessageAndInnerException_SetsBoth()
    {
        // Arrange
        string message = string.Empty;
        Exception innerException = new InvalidOperationException("Inner error");

        // Act
        NotFoundException exception = new(message, innerException);

        // Assert
        exception.Message.Should().Be(string.Empty);
        exception.InnerException.Should().Be(innerException);
    }

    #endregion

    #region Exception inheritance

    [Fact]
    public void NotFoundException_IsException()
    {
        // Arrange
        NotFoundException exception = new("Test");

        // Act & Assert
        exception.Should().BeAssignableTo<Exception>();
    }

    #endregion
}
