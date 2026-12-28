using application.Common;
using application.Products.Commands;
using application.Products.Dtos;
using domain.Audit;
using domain.Categories;
using domain.Products;
using FluentValidation;

namespace application.Products.UseCases;

public sealed class CreateProductUseCase(
    IProductRepository repository,
    ICategoryRepository categories,
    IAuditRepository audit,
    IValidator<CreateProductCommand> validator)
{
    public async Task<Result<ProductResponse>> ExecuteAsync(
        CreateProductCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        // El validador garantiza que CategoryId y Price vienen informados.
        var categoryId = command.CategoryId!.Value;

        var categoryError = await ProductCategoryCheck.EnsureUsableAsync(categories, categoryId, cancellationToken);
        if (categoryError is not null)
        {
            return categoryError;
        }

        if (await repository.SkuExistsAsync(command.Sku.Trim(), excludeId: null, cancellationToken))
        {
            return ProductErrors.DuplicateSku();
        }

        var product = Product.Create(
            command.Name,
            command.Sku,
            command.Price!.Value,
            command.Description,
            command.Barcode,
            categoryId);
        repository.Add(product);
        ProductAudit.Created(audit, actor, ProductResponse.FromEntity(product));

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ProductSkuConflictException)
        {
            // Otra petición guardó el mismo SKU entre la comprobación y el guardado.
            return ProductErrors.DuplicateSku();
        }

        return ProductResponse.FromEntity(product);
    }
}
