using System.Globalization;
using domain.Products;

namespace UnitTests.Application;

/// <summary>
/// Repositorio en memoria para los tests de los casos de uso de productos. Compara el SKU sin distinguir
/// mayúsculas ni acentos, como la collation de la base (D-04), y cuenta las llamadas para comprobar que la
/// validación las evita.
/// </summary>
internal sealed class FakeProductRepository : IProductRepository
{
    private readonly List<Product> _products = [];

    public int Calls { get; private set; }

    public int SaveChangesCalls { get; private set; }

    /// <summary>Si es verdadero, el próximo guardado simula la violación del índice único del SKU.</summary>
    public bool ThrowConflictOnSave { get; set; }

    /// <summary>Si es verdadero, el próximo guardado simula que otra petición eliminó el producto.</summary>
    public bool ThrowNotFoundOnSave { get; set; }

    public IReadOnlyList<Product> Stored => _products;

    public void Seed(params Product[] products) => _products.AddRange(products);

    public Task<IReadOnlyList<Product>> ListAsync(bool? isActive, CancellationToken cancellationToken)
    {
        Calls++;
        IReadOnlyList<Product> result = _products
            .Where(product => isActive is null || product.IsActive == isActive)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(_products.FirstOrDefault(product => product.Id == id));
    }

    public Task<bool> SkuExistsAsync(string sku, Guid? excludeId, CancellationToken cancellationToken)
    {
        Calls++;
        var exists = _products.Any(product =>
            product.Id != excludeId &&
            string.Compare(
                product.Sku,
                sku,
                CultureInfo.InvariantCulture,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);
        return Task.FromResult(exists);
    }

    public void Add(Product product)
    {
        Calls++;
        _products.Add(product);
    }

    public void Remove(Product product)
    {
        Calls++;
        _products.Remove(product);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Calls++;
        SaveChangesCalls++;
        if (ThrowConflictOnSave)
        {
            throw new ProductSkuConflictException("SKU duplicado (simulado).");
        }

        if (ThrowNotFoundOnSave)
        {
            throw new ProductNotFoundException("Producto eliminado (simulado).");
        }

        return Task.CompletedTask;
    }
}
