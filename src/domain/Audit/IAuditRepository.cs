namespace domain.Audit;

/// <summary>Contrato de la bitácora: solo agrega y consulta (R-AUD-02).</summary>
public interface IAuditRepository
{
    /// <summary>
    /// Deja la entrada pendiente; se guarda con el mismo <c>SaveChanges</c> de la acción que registra (R-AUD-01).
    /// </summary>
    void Add(AuditEntry entry);

    /// <summary>Entradas de un registro, de la más antigua a la más reciente.</summary>
    Task<IReadOnlyList<AuditEntry>> ListByEntityAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken);
}
