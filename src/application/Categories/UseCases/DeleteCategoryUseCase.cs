using application.Common;
using domain.Categories;

namespace application.Categories.UseCases;

public sealed class DeleteCategoryUseCase(ICategoryRepository repository)
{
    public async Task<Result> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await repository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return CategoryErrors.NotFound(id);
        }

        repository.Remove(category);
        await repository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
