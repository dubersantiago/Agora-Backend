using domain.Audit;
using Microsoft.EntityFrameworkCore;

namespace infrastructure.Persistence.Repositories;

public sealed class AuditRepository(AgoraDbContext context) : IAuditRepository
{
    public void Add(AuditEntry entry) => context.AuditEntries.Add(entry);

    public async Task<IReadOnlyList<AuditEntry>> ListByEntityAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken) =>
        await context.AuditEntries
            .AsNoTracking()
            .Where(entry => entry.EntityType == entityType && entry.EntityId == entityId)
            .OrderBy(entry => entry.OccurredAt)
            .ToListAsync(cancellationToken);
}
