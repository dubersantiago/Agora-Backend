using application.Common;
using application.Products.Dtos;
using domain.Audit;
using domain.Products;

namespace application.Products.UseCases;

public sealed class DeleteProductUseCase(IProductRepository repository, IAuditRepository audit)
{
    public async Task<Result> ExecuteAsync(
        Guid id,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var product = await repository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return ProductErrors.NotFound(id);
        }

        repository.Remove(product);
        ProductAudit.Deleted(audit, actor, ProductResponse.FromEntity(product));

        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (ProductNotFoundException)
        {
            // Otra petición lo eliminó entre la lectura y el guardado.
            return ProductErrors.NotFound(id);
        }

        return Result.Success();
    }
}
