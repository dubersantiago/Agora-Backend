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

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (CategoryNotFoundException)
        {
            // Otra petición la eliminó entre la lectura y el guardado.
            return CategoryErrors.NotFound(id);
        }
        catch (CategoryInUseException)
        {
            return CategoryErrors.InUse();
        }

        return Result.Success();
    }
}
