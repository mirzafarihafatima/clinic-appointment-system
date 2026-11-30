namespace Clinic.Application.Abstractions;

/// <summary>
/// Raised by the storage layer when a unique rule in the database is broken,
/// e.g. two people booking the same slot at the same moment.
/// </summary>
public sealed class DuplicateRecordException(string message, Exception? inner = null) : Exception(message, inner);
