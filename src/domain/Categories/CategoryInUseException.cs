namespace domain.Categories;

/// <summary>
/// La lanza el repositorio al guardar cuando la base rechaza eliminar una categoría porque tiene productos asociados.
/// </summary>
public sealed class CategoryInUseException(string message, Exception? innerException = null)
    : Exception(message, innerException);
