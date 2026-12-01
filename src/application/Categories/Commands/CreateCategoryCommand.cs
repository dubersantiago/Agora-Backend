namespace application.Categories.Commands;

/// <summary>Alta de categoría; la categoría se crea siempre activa (D-11).</summary>
public sealed record CreateCategoryCommand(string Name, string? Description);
