using domain.Categories;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(AgoraDbContext context) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListAsync(bool? isActive, CancellationToken cancellationToken)
    {
        var query = context.Categories.AsNoTracking();

        if (isActive is not null)
        {
            query = query.Where(category => category.IsActive == isActive.Value);
        }

        return await query
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
    }

    // Con seguimiento: los casos de uso modifican o eliminan la entidad y luego guardan (ver ICategoryRepository).
    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    // La comparación la hace MySQL con la collation de la columna (utf8mb4_0900_ai_ci):
    // no distingue mayúsculas ni acentos (D-09).
    public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken) =>
        context.Categories
            .AsNoTracking()
            .AnyAsync(
                category => category.Name == name && (excludeId == null || category.Id != excludeId),
                cancellationToken);

    public void Add(Category category) => context.Categories.Add(category);

    public void Remove(Category category) => context.Categories.Remove(category);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Sin tokens de concurrencia, EF solo la lanza cuando el UPDATE/DELETE no afecta filas: la fila ya no existe.
            throw new CategoryNotFoundException("La categoría ya no existe.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            // El único índice único de Categories además de la PK (Guid generado en el dominio) es IX_Categories_Name.
            throw new CategoryNameConflictException("Ya existe una categoría con ese nombre.", exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.RowIsReferenced2 })
        {
            // Products.CategoryId referencia a Categories con DeleteBehavior.Restrict (PRD-001 D-02).
            throw new CategoryInUseException("La categoría tiene productos asociados.", exception);
        }
    }
}
