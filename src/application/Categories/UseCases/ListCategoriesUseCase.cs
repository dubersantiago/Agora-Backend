using application.Categories.Dtos;
using domain.Categories;

namespace application.Categories.UseCases;

public sealed class ListCategoriesUseCase(ICategoryRepository repository)
{
    /// <param name="isActive">Si tiene valor, devuelve solo las categorías con ese estado (D-04).</param>
    public async Task<IReadOnlyList<CategoryResponse>> ExecuteAsync(
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var categories = await repository.ListAsync(isActive, cancellationToken);
        return categories.Select(CategoryResponse.FromEntity).ToList();
    }
}
