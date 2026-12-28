namespace application.Common;

/// <summary>Usuario que hace la acción; se copia en la bitácora.</summary>
public sealed record Actor(Guid Id, string Email);
