namespace application.Categories.Commands;

/// <param name="IsActive">Opcional; por defecto <c>true</c>.</param>
public sealed record CreateCategoryCommand(string Name, string? Description, bool? IsActive);
