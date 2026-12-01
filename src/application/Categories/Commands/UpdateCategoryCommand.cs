namespace application.Categories.Commands;

/// <param name="IsActive">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
public sealed record UpdateCategoryCommand(Guid Id, string Name, string? Description, bool? IsActive);
