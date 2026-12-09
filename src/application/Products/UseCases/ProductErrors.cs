using application.Common;
using application.Products.Commands;

namespace application.Products.UseCases;

internal static class ProductErrors
{
    public static Error NotFound(Guid id) => Error.NotFound($"No existe el producto '{id}'.");

    public static Error DuplicateSku() => Error.Conflict("Ya existe un producto con ese SKU.");

    // La categoría viene en el cuerpo, no en la ruta: se reporta como error de validación del campo (D-06).
    public static Error CategoryNotFound() => CategoryError("La categoría no existe.");

    public static Error CategoryInactive() => CategoryError("La categoría está inactiva.");

    private static Error CategoryError(string message) =>
        Error.Validation(new Dictionary<string, string[]>
        {
            [nameof(CreateProductCommand.CategoryId)] = [message],
        });
}
