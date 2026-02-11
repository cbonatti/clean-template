namespace MyTemplaceX.Domain.Entities;

/// <summary>
/// Base class for entities that support soft delete functionality.
/// Provides common properties for tracking when and by whom an entity was deleted.
/// </summary>
public abstract class SoftDeletableEntity
{
    /// <summary>
    /// Date and time when the entity was soft deleted. Null if the entity is not deleted.
    /// </summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// ID of the user who performed the soft delete operation.
    /// </summary>
    public Guid? DeletedByUserId { get; set; }

    /// <summary>
    /// Name of the user who performed the soft delete operation.
    /// </summary>
    public string? DeletedByUserName { get; set; }

    /// <summary>
    /// Indicates whether the entity is soft deleted.
    /// </summary>
    public bool IsDeleted => DeletedAt.HasValue;
}

