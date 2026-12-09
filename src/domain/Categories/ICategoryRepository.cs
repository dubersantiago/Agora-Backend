namespace domain.Categories;

/// <summary>
/// Contrato de persistencia de categorías. Lo implementa la capa de infraestructura.
/// </summary>
public interface ICategoryRepository
{
    /// <summary>Lista las categorías; si <paramref name="isActive"/> tiene valor, filtra por ese estado.</summary>
    Task<IReadOnlyList<Category>> ListAsync(bool? isActive, CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene la categoría con seguimiento de cambios: los casos de uso la modifican o la eliminan y luego
    /// llaman a <see cref="SaveChangesAsync"/>, así que la implementación no debe usar consultas sin seguimiento.
    /// </summary>
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Indica si ya existe una categoría con ese nombre, sin distinguir mayúsculas ni acentos.
    /// <paramref name="excludeId"/> permite ignorar la propia categoría al actualizar.
    /// </summary>
    Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken);

    void Add(Category category);

    void Remove(Category category);

    /// <summary>Guarda los cambios pendientes.</summary>
    /// <exception cref="CategoryNameConflictException">
    /// El nombre choca con otra categoría (p. ej. dos altas simultáneas con el mismo nombre).
    /// </exception>
    /// <exception cref="CategoryNotFoundException">
    /// La categoría que se modifica o elimina ya no existe (otra petición la eliminó después de leerla).
    /// </exception>
    /// <exception cref="CategoryInUseException">
    /// Se intenta eliminar una categoría que tiene productos asociados.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
