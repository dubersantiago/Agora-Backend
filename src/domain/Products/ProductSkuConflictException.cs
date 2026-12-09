namespace domain.Products;

/// <summary>
/// La lanza el repositorio cuando la base rechaza un SKU de producto duplicado.
/// </summary>
public sealed class ProductSkuConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
