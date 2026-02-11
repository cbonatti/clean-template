namespace MyTemplaceX.Domain.Exceptions;

/// <summary>
/// Neutral persistence exception: unique constraint violation (e.g. duplicate key).
/// Application layer translates this into use-case errors (message, HTTP status, etc.).
/// </summary>
public sealed class UniqueConstraintViolationException : Exception
{
    public UniqueConstraintViolationException(string? constraintName = null, Exception? innerException = null)
        : base("A unique constraint was violated.", innerException)
    {
        ConstraintName = constraintName;
    }

    public string? ConstraintName { get; }
}
