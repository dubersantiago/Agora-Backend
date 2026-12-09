using application.Common;
using application.Products.Dtos;
using domain.Products;

namespace application.Products.UseCases;

public sealed class GetProductByIdUseCase(IProductRepository repository)
{
    public async Task<Result<ProductResponse>> ExecuteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await repository.GetByIdAsync(id, cancellationToken);
        return product is null ? ProductErrors.NotFound(id) : ProductResponse.FromEntity(product);
    }
}
