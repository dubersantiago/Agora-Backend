using domain.Categories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    // MySQL no guarda la zona horaria: Pomelo devuelve las fechas con Kind = Unspecified.
    // Se marcan como UTC al leer porque el dominio siempre las escribe en UTC.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(category => category.Id);

        // El Id lo genera el dominio (Category.Create); se guarda como char(36), el formato por defecto de Pomelo.
        builder.Property(category => category.Id)
            .ValueGeneratedNever();

        builder.Property(category => category.Name)
            .IsRequired()
            .HasMaxLength(Category.NameMaxLength);

        // La migración declara CHARACTER SET utf8mb4 sin COLLATE: MySQL aplica la collation por defecto
        // del charset (_ci), así que el índice no distingue mayúsculas de minúsculas.
        builder.HasIndex(category => category.Name)
            .IsUnique();

        builder.Property(category => category.Description)
            .HasMaxLength(Category.DescriptionMaxLength);

        builder.Property(category => category.IsActive)
            .IsRequired();

        builder.Property(category => category.CreatedAt)
            .IsRequired()
            .HasConversion(UtcConverter);

        builder.Property(category => category.UpdatedAt)
            .HasConversion(UtcConverter);
    }
}
