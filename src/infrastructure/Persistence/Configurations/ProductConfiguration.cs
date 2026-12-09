using domain.Categories;
using domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    // Igual que en CategoryConfiguration: MySQL no guarda la zona horaria y Pomelo devuelve Kind = Unspecified;
    // se marcan como UTC al leer porque el dominio siempre las escribe en UTC.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(product => product.Id);

        // El Id lo genera el dominio (Product.Create); se guarda como char(36), el formato por defecto de Pomelo.
        builder.Property(product => product.Id)
            .ValueGeneratedNever();

        builder.Property(product => product.Name)
            .IsRequired()
            .HasMaxLength(Product.NameMaxLength);

        // Sin COLLATE explícito: MySQL aplica la collation por defecto del charset (_ci), así que el índice no
        // distingue mayúsculas de minúsculas ni acentos (D-04), igual que Categories.Name.
        builder.Property(product => product.Sku)
            .IsRequired()
            .HasMaxLength(Product.SkuMaxLength);

        builder.HasIndex(product => product.Sku)
            .IsUnique();

        // decimal(10,2): 8 enteros y 2 decimales; coincide con Product.PriceMax (D-05).
        builder.Property(product => product.Price)
            .IsRequired()
            .HasPrecision(10, Product.PriceDecimals);

        builder.Property(product => product.Description)
            .HasMaxLength(Product.DescriptionMaxLength);

        builder.Property(product => product.Barcode)
            .HasMaxLength(Product.BarcodeMaxLength);

        // FK obligatoria sin cascada (D-02): no se puede borrar una categoría que tiene productos.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(product => product.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(product => product.IsActive)
            .IsRequired();

        builder.Property(product => product.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverter);

        builder.Property(product => product.UpdatedAt)
            .HasConversion(UtcConverter);
    }
}
