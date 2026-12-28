using application.Common;
using application.Products.Commands;
using application.Products.Dtos;
using domain.Audit;
using domain.Categories;
using domain.Products;
using FluentValidation;

namespace application.Products.UseCases;

public sealed class UpdateProductUseCase(
    IProductRepository repository,
    ICategoryRepository categories,
    IAuditRepository audit,
    IValidator<UpdateProductCommand> validator)
{
    public async Task<Result<ProductResponse>> ExecuteAsync(
        UpdateProductCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var product = await repository.GetByIdAsync(command.Id, cancellationToken);
        if (product is null)
        {
            return ProductErrors.NotFound(command.Id);
        }

        // El validador garantiza que CategoryId, Price e IsActive vienen informados.
        var categoryId = command.CategoryId!.Value;

        // D-06: la categoría se exige existente y activa solo si cambia; si no, se puede seguir editando el
        // producto aunque su categoría se haya desactivado.
        if (categoryId != product.CategoryId)
        {
            var categoryError =
                await ProductCategoryCheck.EnsureUsableAsync(categories, categoryId, cancellationToken);
            if (categoryError is not null)
            {
                return categoryError;
            }
        }

        if (await repository.SkuExistsAsync(command.Sku.Trim(), excludeId: command.Id, cancellationToken))
        {
            return ProductErrors.DuplicateSku();
        }

        var previous = ProductResponse.FromEntity(product);

        product.Update(
            command.Name,
            command.Sku,
            command.Price!.Value,
            command.Description,
            command.Barcode,
            categoryId);

        if (command.IsActive!.Value)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        ProductAudit.Updated(audit, actor, previous, ProductResponse.FromEntity(product));

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ProductSkuConflictException)
        {
            // Otra petición guardó el mismo SKU entre la comprobación y el guardado.
            return ProductErrors.DuplicateSku();
        }
        catch (ProductNotFoundException)
        {
            // Otra petición lo eliminó entre la lectura y el guardado.
            return ProductErrors.NotFound(command.Id);
        }

        return ProductResponse.FromEntity(product);
    }
}
