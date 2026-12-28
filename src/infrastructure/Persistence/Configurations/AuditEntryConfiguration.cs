using domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace infrastructure.Persistence.Configurations;

/// <summary>Sin claves foráneas: la bitácora no depende de que sigan existiendo el usuario o el registro.</summary>
public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    // Igual que en ProductConfiguration: MySQL no guarda la zona horaria.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Id)
            .ValueGeneratedNever();

        builder.Property(entry => entry.OccurredAt)
            .IsRequired()
            .HasConversion(UtcConverter);

        builder.Property(entry => entry.UserName)
            .IsRequired()
            .HasMaxLength(AuditEntry.UserNameMaxLength);

        builder.Property(entry => entry.Action)
            .IsRequired()
            .HasMaxLength(AuditEntry.ActionMaxLength);

        builder.Property(entry => entry.EntityType)
            .HasMaxLength(AuditEntry.EntityTypeMaxLength);

        builder.Property(entry => entry.EntityId)
            .HasMaxLength(AuditEntry.EntityIdMaxLength);

        builder.Property(entry => entry.Before);

        builder.Property(entry => entry.After);

        builder.Property(entry => entry.Reason)
            .HasMaxLength(AuditEntry.ReasonMaxLength);

        builder.Property(entry => entry.AuthorizedById);

        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId });
    }
}
