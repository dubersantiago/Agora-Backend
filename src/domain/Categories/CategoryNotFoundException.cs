namespace domain.Categories;

/// <summary>
/// La lanza el repositorio al guardar cuando la categoría ya no existe en la base
/// (otra petición la eliminó después de leerla).
/// </summary>
public sealed class CategoryNotFoundException(string message, Exception? innerException = null)
    : Exception(message, innerException);
