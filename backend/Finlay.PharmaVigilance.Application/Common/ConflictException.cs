namespace Finlay.PharmaVigilance.Application.Common;

/// <summary>Somebody changed the data in the meantime; nothing was saved.</summary>
public class ConflictException(string message) : Exception(message);
