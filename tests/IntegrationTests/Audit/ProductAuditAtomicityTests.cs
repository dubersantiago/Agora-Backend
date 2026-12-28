using application.Common;
using application.Products.Commands;
using application.Products.UseCases;
using application.Products.Validators;
using domain.Audit;
using domain.Categories;
using domain.Products;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Audit;

/// <summary>
/// R-AUD-01 con los casos de uso y repositorios reales sobre SQLite en memoria (BE-02 D-03). Los fallos se
/// provocan con triggers que abortan la escritura en una de las dos tablas.
/// </summary>
public sealed class ProductAuditAtomicityTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Category _category = Category.Create("Papelería", null);
    private readonly Product _product;
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");

    public ProductAuditAtomicityTests()
    {
        _product = Product.Create("Cuaderno", "CUA-001", 10m, null, null, _category.Id);

        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
        context.AddRange(_category, _product);
        context.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    private AgoraDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AgoraDbContext>().UseSqlite(_connection).Options);

    private void FailOn(string operation, string table)
    {
        using var command = _connection.CreateCommand();
        command.CommandText =
            $"CREATE TRIGGER Fail BEFORE {operation} ON {table} BEGIN SELECT RAISE(ABORT, 'fallo'); END";
        command.ExecuteNonQuery();
    }

    private async Task CreateProductAsync()
    {
        using var context = CreateContext();
        var useCase = new CreateProductUseCase(
            new ProductRepository(context),
            new CategoryRepository(context),
            new AuditRepository(context),
            new CreateProductCommandValidator());
        var command = new CreateProductCommand("Libreta", "LIB-001", 5m, null, null, _category.Id);

        await useCase.ExecuteAsync(command, _actor);
    }

    private async Task ChangePriceAsync()
    {
        using var context = CreateContext();
        var useCase = new UpdateProductUseCase(
            new ProductRepository(context),
            new CategoryRepository(context),
            new AuditRepository(context),
            new UpdateProductCommandValidator());
        var command = new UpdateProductCommand(
            _product.Id, _product.Name, _product.Sku, 20m, null, null, _category.Id, true);

        await useCase.ExecuteAsync(command, _actor);
    }

    private async Task DeleteProductAsync()
    {
        using var context = CreateContext();
        var useCase = new DeleteProductUseCase(new ProductRepository(context), new AuditRepository(context));

        await useCase.ExecuteAsync(_product.Id, _actor);
    }

    [Fact]
    public async Task SuccessfulDelete_RemovesProductAndSavesEntry()
    {
        await DeleteProductAsync();

        using var context = CreateContext();
        Assert.Empty(context.Products);
        Assert.Equal(AuditActions.ProductDeleted, context.AuditEntries.Single().Action);
    }

    [Fact]
    public async Task FailedDelete_LeavesNoEntry()
    {
        FailOn("DELETE", "Products");

        await Assert.ThrowsAsync<DbUpdateException>(DeleteProductAsync);

        using var context = CreateContext();
        Assert.Empty(context.AuditEntries);
        Assert.Single(context.Products);
    }

    [Fact]
    public async Task FailedEntry_DoesNotDeleteTheProduct()
    {
        FailOn("INSERT", "AuditEntries");

        await Assert.ThrowsAsync<DbUpdateException>(DeleteProductAsync);

        using var context = CreateContext();
        Assert.Single(context.Products);
        Assert.Empty(context.AuditEntries);
    }

    [Fact]
    public async Task SuccessfulActions_SaveProductAndEntry()
    {
        await CreateProductAsync();
        await ChangePriceAsync();

        using var context = CreateContext();
        Assert.Equal(2, await context.Products.CountAsync());
        Assert.Equal(
            [AuditActions.ProductCreated, AuditActions.PriceChanged],
            await context.AuditEntries.OrderBy(entry => entry.OccurredAt).Select(entry => entry.Action).ToListAsync());
    }

    [Fact]
    public async Task FailedCreate_LeavesNoEntry()
    {
        FailOn("INSERT", "Products");

        await Assert.ThrowsAsync<DbUpdateException>(CreateProductAsync);

        using var context = CreateContext();
        Assert.Empty(context.AuditEntries);
        Assert.Single(context.Products);
    }

    [Fact]
    public async Task FailedUpdate_LeavesNoEntry()
    {
        FailOn("UPDATE", "Products");

        await Assert.ThrowsAsync<DbUpdateException>(ChangePriceAsync);

        using var context = CreateContext();
        Assert.Empty(context.AuditEntries);
        Assert.Equal(10m, context.Products.Single().Price);
    }

    [Fact]
    public async Task FailedEntry_DoesNotCreateTheProduct()
    {
        FailOn("INSERT", "AuditEntries");

        await Assert.ThrowsAsync<DbUpdateException>(CreateProductAsync);

        using var context = CreateContext();
        Assert.Single(context.Products);
        Assert.Empty(context.AuditEntries);
    }

    [Fact]
    public async Task FailedEntry_DoesNotChangeTheProduct()
    {
        FailOn("INSERT", "AuditEntries");

        await Assert.ThrowsAsync<DbUpdateException>(ChangePriceAsync);

        using var context = CreateContext();
        Assert.Equal(10m, context.Products.Single().Price);
        Assert.Empty(context.AuditEntries);
    }
}
