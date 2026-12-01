using application.Categories.Commands;
using application.Categories.Dtos;
using application.Common;
using domain.Categories;
using FluentValidation;

namespace application.Categories.UseCases;

public sealed class CreateCategoryUseCase(
    ICategoryRepository repository,
    IValidator<CreateCategoryCommand> validator)
{
    public async Task<Result<CategoryResponse>> ExecuteAsync(
        CreateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        if (await repository.NameExistsAsync(command.Name.Trim(), excludeId: null, cancellationToken))
        {
            return CategoryErrors.DuplicateName();
        }

        var category = Category.Create(command.Name, command.Description, command.IsActive ?? true);
        repository.Add(category);

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (CategoryNameConflictException)
        {
            // Otra petición guardó el mismo nombre entre la comprobación y el guardado.
            return CategoryErrors.DuplicateName();
        }

        return CategoryResponse.FromEntity(category);
    }
}
