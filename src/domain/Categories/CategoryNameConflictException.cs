namespace domain.Categories;

/// <summary>
/// La lanza el repositorio cuando la base rechaza un nombre de categoría duplicado.
/// </summary>
public sealed class CategoryNameConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
