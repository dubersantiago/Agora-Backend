using domain.Common;

namespace domain.Audit;

/// <summary>Registro de la bitácora (BE-02). No tiene métodos de cambio: nadie edita ni borra un registro (R-AUD-02).</summary>
public sealed class AuditEntry
{
    public const int UserNameMaxLength = 256;
    public const int ActionMaxLength = 50;
    public const int EntityTypeMaxLength = 50;
    public const int EntityIdMaxLength = 50;
    public const int ReasonMaxLength = 500;

    public Guid Id { get; private set; }

    /// <summary>Fecha y hora en UTC; la pone la aplicación.</summary>
    public DateTime OccurredAt { get; private set; }

    /// <summary>Nulo cuando quien actúa no es un usuario registrado (p. ej. un login fallido).</summary>
    public Guid? UserId { get; private set; }

    /// <summary>Email copiado al momento de la acción.</summary>
    public string UserName { get; private set; } = string.Empty;

    public string Action { get; private set; } = string.Empty;
    public string? EntityType { get; private set; }
    public string? EntityId { get; private set; }

    /// <summary>JSON con los campos que cambian, antes del cambio.</summary>
    public string? Before { get; private set; }

    /// <summary>JSON con los campos que cambian, después del cambio.</summary>
    public string? After { get; private set; }

    public string? Reason { get; private set; }
    public Guid? AuthorizedById { get; private set; }

    // Requerido por EF Core.
    private AuditEntry()
    {
    }

    public static AuditEntry Create(
        Guid? userId,
        string userName,
        string action,
        string? entityType = null,
        string? entityId = null,
        string? before = null,
        string? after = null,
        string? reason = null,
        Guid? authorizedById = null)
    {
        var normalizedEntityType = TextRules.Optional(entityType, EntityTypeMaxLength, "El tipo de registro afectado");
        var normalizedEntityId = TextRules.Optional(entityId, EntityIdMaxLength, "El registro afectado");
        if (normalizedEntityType is null != normalizedEntityId is null)
        {
            throw new DomainException("El registro afectado necesita tipo y referencia.");
        }

        return new AuditEntry
        {
            Id = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            UserId = userId,
            UserName = TextRules.Required(userName, UserNameMaxLength, "El usuario"),
            Action = TextRules.Required(action, ActionMaxLength, "La acción"),
            EntityType = normalizedEntityType,
            EntityId = normalizedEntityId,
            Before = before,
            After = after,
            Reason = TextRules.Optional(reason, ReasonMaxLength, "El motivo"),
            AuthorizedById = authorizedById,
        };
    }
}
