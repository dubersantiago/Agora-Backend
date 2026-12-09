using domain.Common;

namespace domain.Categories;

public sealed class Category
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Fecha de la última modificación en UTC; nula hasta la primera edición.</summary>
    public DateTime? UpdatedAt { get; private set; }

    // Requerido por EF Core.
    private Category()
    {
    }

    /// <summary>Crea una categoría activa (D-11).</summary>
    public static Category Create(string name, string? description)
    {
        return new Category
        {
            Id = Guid.NewGuid(),
            Name = NormalizeName(name),
            Description = NormalizeDescription(description),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description)
    {
        // Validar ambos campos antes de asignar para no dejar la entidad a medio cambiar.
        var normalizedName = NormalizeName(name);
        var normalizedDescription = NormalizeDescription(description);

        Name = normalizedName;
        Description = normalizedDescription;
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;

    private static string NormalizeName(string name) =>
        TextRules.Required(name, NameMaxLength, "El nombre de la categoría");

    private static string? NormalizeDescription(string? description) =>
        TextRules.Optional(description, DescriptionMaxLength, "La descripción de la categoría");
}
