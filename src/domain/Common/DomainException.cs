namespace domain.Common;

/// <summary>
/// Se lanza cuando una operación viola una invariante del dominio.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
