using application.Categories.Dtos;
using application.Common;
using domain.Categories;

namespace application.Categories.UseCases;

public sealed class GetCategoryByIdUseCase(ICategoryRepository repository)
{
    public async Task<Result<CategoryResponse>> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await repository.GetByIdAsync(id, cancellationToken);
        return category is null ? CategoryErrors.NotFound(id) : CategoryResponse.FromEntity(category);
    }
}
