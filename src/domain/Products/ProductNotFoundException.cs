namespace domain.Products;

/// <summary>
/// La lanza el repositorio al guardar cuando el producto ya no existe en la base
/// (otra petición lo eliminó después de leerlo).
/// </summary>
public sealed class ProductNotFoundException(string message, Exception? innerException = null)
    : Exception(message, innerException);
