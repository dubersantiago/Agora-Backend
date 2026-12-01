using domain.Categories;
using domain.Common;

namespace UnitTests.Domain;

public class CategoryTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithBlankName_Throws(string? name)
    {
        Assert.Throws<DomainException>(() => Category.Create(name!, null));
    }

    [Fact]
    public void Create_WithNameLongerThanMax_Throws()
    {
        var name = new string('a', Category.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => Category.Create(name, null));
    }

    [Fact]
    public void Create_WithNameAtMaxAfterTrim_Succeeds()
    {
        var name = $"  {new string('a', Category.NameMaxLength)}  ";

        var category = Category.Create(name, null);

        Assert.Equal(Category.NameMaxLength, category.Name.Length);
    }

    [Fact]
    public void Create_WithDescriptionLongerThanMax_Throws()
    {
        var description = new string('a', Category.DescriptionMaxLength + 1);

        Assert.Throws<DomainException>(() => Category.Create("Libros", description));
    }

    [Fact]
    public void Create_TrimsNameAndDescription()
    {
        var category = Category.Create("  Libros  ", "  Textos y novelas  ");

        Assert.Equal("Libros", category.Name);
        Assert.Equal("Textos y novelas", category.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankDescription_StoresNull(string? description)
    {
        var category = Category.Create("Libros", description);

        Assert.Null(category.Description);
    }

    [Fact]
    public void Create_SetsIdentityAndAuditDefaults()
    {
        var before = DateTime.UtcNow;

        var category = Category.Create("Libros", null);

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.True(category.IsActive);
        Assert.Equal(DateTimeKind.Utc, category.CreatedAt.Kind);
        Assert.InRange(category.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Create_GeneratesDifferentIds()
    {
        var first = Category.Create("Libros", null);
        var second = Category.Create("Música", null);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Update_ChangesDataAndSetsUpdatedAt()
    {
        var category = Category.Create("Libros", "Antes");

        category.Update("  Música  ", "   ");

        Assert.Equal("Música", category.Name);
        Assert.Null(category.Description);
        Assert.NotNull(category.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, category.UpdatedAt.Value.Kind);
        Assert.True(category.UpdatedAt >= category.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_WithBlankName_ThrowsAndKeepsState(string name)
    {
        var category = Category.Create("Libros", "Antes");

        Assert.Throws<DomainException>(() => category.Update(name, "Después"));

        Assert.Equal("Libros", category.Name);
        Assert.Equal("Antes", category.Description);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Update_WithDescriptionLongerThanMax_ThrowsAndKeepsState()
    {
        var category = Category.Create("Libros", "Antes");
        var description = new string('a', Category.DescriptionMaxLength + 1);

        Assert.Throws<DomainException>(() => category.Update("Música", description));

        Assert.Equal("Libros", category.Name);
        Assert.Equal("Antes", category.Description);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Update_WithNameLongerThanMax_ThrowsAndKeepsState()
    {
        var category = Category.Create("Libros", "Antes");
        var name = new string('a', Category.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => category.Update(name, null));

        Assert.Equal("Libros", category.Name);
        Assert.Equal("Antes", category.Description);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Deactivate_WhenActive_SetsInactiveAndUpdatedAt()
    {
        var category = Category.Create("Libros", null);

        category.Deactivate();

        Assert.False(category.IsActive);
        Assert.NotNull(category.UpdatedAt);
    }

    [Fact]
    public void Activate_WhenInactive_SetsActiveAndUpdatedAt()
    {
        var category = Category.Create("Libros", null);
        category.Deactivate();
        var deactivatedAt = category.UpdatedAt!.Value;
        WaitForClockToPass(deactivatedAt);

        category.Activate();

        Assert.True(category.IsActive);
        Assert.True(category.UpdatedAt > deactivatedAt);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_DoesNotSetUpdatedAt()
    {
        var category = Category.Create("Libros", null);

        category.Activate();

        Assert.True(category.IsActive);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_DoesNotChangeUpdatedAt()
    {
        var category = Category.Create("Libros", null);
        category.Deactivate();
        var deactivatedAt = category.UpdatedAt!.Value;
        WaitForClockToPass(deactivatedAt);

        category.Deactivate();

        Assert.False(category.IsActive);
        Assert.Equal(deactivatedAt, category.UpdatedAt);
    }

    // Category usa DateTime.UtcNow: esperar a que el reloj avance garantiza que un Touch() posterior
    // deje una fecha distinta (D-11 impide crear inactivas con UpdatedAt nulo).
    private static void WaitForClockToPass(DateTime moment) =>
        SpinWait.SpinUntil(() => DateTime.UtcNow > moment);
}
