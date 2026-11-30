namespace Clinic.Domain.Common;

/// <summary>
/// Base class for all entities. Identity is assigned by the database.
/// </summary>
public abstract class Entity
{
    public int Id { get; protected set; }
}
