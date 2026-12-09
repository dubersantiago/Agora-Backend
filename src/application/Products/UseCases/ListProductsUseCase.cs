using application.Products.Dtos;
using domain.Products;

namespace application.Products.UseCases;

public sealed class ListProductsUseCase(IProductRepository repository)
{
    /// <param name="isActive">Si tiene valor, devuelve solo los productos con ese estado.</param>
    public async Task<IReadOnlyList<ProductResponse>> ExecuteAsync(
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var products = await repository.ListAsync(isActive, cancellationToken);
        return products.Select(ProductResponse.FromEntity).ToList();
    }
}
