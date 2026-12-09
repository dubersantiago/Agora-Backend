namespace domain.Products;

/// <summary>
/// Contrato de persistencia de productos. Lo implementa la capa de infraestructura.
/// </summary>
public interface IProductRepository
{
    /// <summary>Lista los productos; si <paramref name="isActive"/> tiene valor, filtra por ese estado.</summary>
    Task<IReadOnlyList<Product>> ListAsync(bool? isActive, CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene el producto con seguimiento de cambios: los casos de uso lo modifican o lo eliminan y luego
    /// llaman a <see cref="SaveChangesAsync"/>, así que la implementación no debe usar consultas sin seguimiento.
    /// </summary>
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Indica si ya existe un producto con ese SKU, sin distinguir mayúsculas ni acentos.
    /// <paramref name="excludeId"/> permite ignorar el propio producto al actualizar.
    /// </summary>
    Task<bool> SkuExistsAsync(string sku, Guid? excludeId, CancellationToken cancellationToken);

    void Add(Product product);

    void Remove(Product product);

    /// <summary>Guarda los cambios pendientes.</summary>
    /// <exception cref="ProductSkuConflictException">
    /// El SKU choca con otro producto (p. ej. dos altas simultáneas con el mismo SKU).
    /// </exception>
    /// <exception cref="ProductNotFoundException">
    /// El producto que se modifica o elimina ya no existe (otra petición lo eliminó después de leerlo).
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
