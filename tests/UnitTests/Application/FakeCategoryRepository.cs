using System.Globalization;
using domain.Categories;

namespace UnitTests.Application;

/// <summary>
/// Repositorio en memoria para los tests de los casos de uso. Compara nombres sin distinguir mayúsculas ni acentos,
/// como la collation de la base (D-09), y cuenta las llamadas para comprobar que la validación las evita.
/// </summary>
internal sealed class FakeCategoryRepository : ICategoryRepository
{
    private readonly List<Category> _categories = [];

    public int Calls { get; private set; }

    public int SaveChangesCalls { get; private set; }

    /// <summary>Si es verdadero, el próximo guardado simula la violación del índice único.</summary>
    public bool ThrowConflictOnSave { get; set; }

    /// <summary>Si es verdadero, el próximo guardado simula que otra petición eliminó la categoría.</summary>
    public bool ThrowNotFoundOnSave { get; set; }

    /// <summary>Si es verdadero, el próximo guardado simula que la categoría tiene productos asociados.</summary>
    public bool ThrowInUseOnSave { get; set; }

    public IReadOnlyList<Category> Stored => _categories;

    public void Seed(params Category[] categories) => _categories.AddRange(categories);

    public Task<IReadOnlyList<Category>> ListAsync(bool? isActive, CancellationToken cancellationToken)
    {
        Calls++;
        IReadOnlyList<Category> result = _categories
            .Where(category => isActive is null || category.IsActive == isActive)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(_categories.FirstOrDefault(category => category.Id == id));
    }

    public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        Calls++;
        var exists = _categories.Any(category =>
            category.Id != excludeId &&
            string.Compare(
                category.Name,
                name,
                CultureInfo.InvariantCulture,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);
        return Task.FromResult(exists);
    }

    public void Add(Category category)
    {
        Calls++;
        _categories.Add(category);
    }

    public void Remove(Category category)
    {
        Calls++;
        _categories.Remove(category);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Calls++;
        SaveChangesCalls++;
        if (ThrowConflictOnSave)
        {
            throw new CategoryNameConflictException("Nombre duplicado (simulado).");
        }

        if (ThrowNotFoundOnSave)
        {
            throw new CategoryNotFoundException("Categoría eliminada (simulado).");
        }

        if (ThrowInUseOnSave)
        {
            throw new CategoryInUseException("Categoría con productos (simulado).");
        }

        return Task.CompletedTask;
    }
}
