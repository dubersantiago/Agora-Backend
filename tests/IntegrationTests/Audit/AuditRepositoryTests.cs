using domain.Audit;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Audit;

/// <summary>Con SQLite en memoria (BE-02 D-03): no cubre diferencias propias de MySQL.</summary>
public sealed class AuditRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public AuditRepositoryTests()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private AgoraDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AgoraDbContext>().UseSqlite(_connection).Options);

    private static AuditEntry Entry(string entityId = "1") =>
        AuditEntry.Create(Guid.NewGuid(), "admin@agora.test", "PRUEBA", "Producto", entityId, after: "{}");

    private async Task<AuditEntry> SaveEntryAsync()
    {
        using var context = CreateContext();
        var entry = Entry();
        new AuditRepository(context).Add(entry);
        await context.SaveChangesAsync();
        return entry;
    }

    [Fact]
    public async Task AddedEntry_CanBeQueriedByEntity()
    {
        var saved = await SaveEntryAsync();
        using var context = CreateContext();

        var entries = await new AuditRepository(context).ListByEntityAsync("Producto", "1", default);

        var entry = Assert.Single(entries);
        Assert.Equal(saved.Id, entry.Id);
        Assert.Equal("admin@agora.test", entry.UserName);
        Assert.Equal("{}", entry.After);
        Assert.Equal(DateTimeKind.Utc, entry.OccurredAt.Kind);
    }

    [Theory]
    [InlineData(EntityState.Modified)]
    [InlineData(EntityState.Deleted)]
    public async Task ChangingASavedEntry_Fails(EntityState state)
    {
        var saved = await SaveEntryAsync();
        using var context = CreateContext();
        context.Entry(await context.AuditEntries.SingleAsync()).State = state;

        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());

        using var reader = CreateContext();
        Assert.Equal(saved.Id, (await reader.AuditEntries.SingleAsync()).Id);
    }
}
