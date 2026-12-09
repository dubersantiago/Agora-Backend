using domain.Products;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace infrastructure.Persistence.Repositories;

public sealed class ProductRepository(AgoraDbContext context) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> ListAsync(bool? isActive, CancellationToken cancellationToken)
    {
        var query = context.Products.AsNoTracking();

        if (isActive is not null)
        {
            query = query.Where(product => product.IsActive == isActive.Value);
        }

        return await query
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
    }

    // Con seguimiento: los casos de uso modifican o eliminan la entidad y luego guardan (ver IProductRepository).
    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    // La comparación la hace MySQL con la collation de la columna: no distingue mayúsculas ni acentos (D-04).
    public Task<bool> SkuExistsAsync(string sku, Guid? excludeId, CancellationToken cancellationToken) =>
        context.Products
            .AsNoTracking()
            .AnyAsync(
                product => product.Sku == sku && (excludeId == null || product.Id != excludeId),
                cancellationToken);

    public void Add(Product product) => context.Products.Add(product);

    public void Remove(Product product) => context.Products.Remove(product);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Sin tokens de concurrencia, EF solo la lanza cuando el UPDATE/DELETE no afecta filas: la fila ya no existe.
            throw new ProductNotFoundException("El producto ya no existe.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            // El único índice único de Products además de la PK (Guid generado en el dominio) es IX_Products_Sku.
            throw new ProductSkuConflictException("Ya existe un producto con ese SKU.", exception);
        }
    }
}
