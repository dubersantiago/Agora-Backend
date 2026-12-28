using domain.Audit;

namespace UnitTests.Application;

/// <summary>Bitácora en memoria: guarda lo que los casos de uso agregan, se guarde o no después.</summary>
internal sealed class FakeAuditRepository : IAuditRepository
{
    private readonly List<AuditEntry> _entries = [];

    public IReadOnlyList<AuditEntry> Entries => _entries;

    public void Add(AuditEntry entry) => _entries.Add(entry);

    public Task<IReadOnlyList<AuditEntry>> ListByEntityAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AuditEntry>>(
            _entries.Where(entry => entry.EntityType == entityType && entry.EntityId == entityId).ToList());
}
