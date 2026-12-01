using application.Categories.Commands;
using application.Categories.Dtos;
using application.Common;
using domain.Categories;
using FluentValidation;

namespace application.Categories.UseCases;

public sealed class UpdateCategoryUseCase(
    ICategoryRepository repository,
    IValidator<UpdateCategoryCommand> validator)
{
    public async Task<Result<CategoryResponse>> ExecuteAsync(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var category = await repository.GetByIdAsync(command.Id, cancellationToken);
        if (category is null)
        {
            return CategoryErrors.NotFound(command.Id);
        }

        if (await repository.NameExistsAsync(command.Name.Trim(), excludeId: command.Id, cancellationToken))
        {
            return CategoryErrors.DuplicateName();
        }

        category.Update(command.Name, command.Description);

        // El validador garantiza que IsActive viene informado.
        if (command.IsActive!.Value)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate();
        }

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (CategoryNameConflictException)
        {
            // Otra petición guardó el mismo nombre entre la comprobación y el guardado.
            return CategoryErrors.DuplicateName();
        }
        catch (CategoryNotFoundException)
        {
            // Otra petición la eliminó entre la lectura y el guardado.
            return CategoryErrors.NotFound(command.Id);
        }

        return CategoryResponse.FromEntity(category);
    }
}
