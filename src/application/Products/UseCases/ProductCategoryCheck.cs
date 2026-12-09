using application.Common;
using domain.Categories;

namespace application.Products.UseCases;

internal static class ProductCategoryCheck
{
    /// <summary>Devuelve el error si la categoría no existe o está inactiva (D-06); <c>null</c> si se puede usar.</summary>
    public static async Task<Error?> EnsureUsableAsync(
        ICategoryRepository categories,
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(categoryId, cancellationToken);
        if (category is null)
        {
            return ProductErrors.CategoryNotFound();
        }

        return category.IsActive ? null : ProductErrors.CategoryInactive();
    }
}
