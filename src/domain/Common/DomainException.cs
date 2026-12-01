namespace domain.Common;

/// <summary>
/// Se lanza cuando una operación viola una invariante del dominio.
/// </summary>
/// <remarks>
/// El mensaje se muestra al cliente de la API (la API responde 400 con el mensaje en <c>detail</c>):
/// escribirlo para el usuario final y no incluir datos internos (ids de otros recursos, configuración,
/// detalles técnicos).
/// </remarks>
public sealed class DomainException(string message) : Exception(message);
