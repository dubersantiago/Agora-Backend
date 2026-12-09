using application.Common;

namespace application.Categories.UseCases;

internal static class CategoryErrors
{
    public static Error NotFound(Guid id) => Error.NotFound($"No existe la categoría '{id}'.");

    public static Error DuplicateName() => Error.Conflict("Ya existe una categoría con ese nombre.");

    public static Error InUse() =>
        Error.Conflict("No se puede eliminar la categoría porque tiene productos asociados.");
}
