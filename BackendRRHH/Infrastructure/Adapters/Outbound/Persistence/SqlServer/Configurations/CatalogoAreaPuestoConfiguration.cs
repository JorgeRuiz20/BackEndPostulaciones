using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class AreaTrabajoCatalogoConfiguration : IEntityTypeConfiguration<AreaTrabajoCatalogo>
{
    public void Configure(EntityTypeBuilder<AreaTrabajoCatalogo> builder)
    {
        builder.ToTable("AreasTrabajo");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Nombre).IsRequired().HasMaxLength(150);
        builder.Property(a => a.Activo).HasDefaultValue(true);
        builder.HasIndex(a => a.Nombre).IsUnique();
    }
}

public class PuestoTrabajoCatalogoConfiguration : IEntityTypeConfiguration<PuestoTrabajoCatalogo>
{
    public void Configure(EntityTypeBuilder<PuestoTrabajoCatalogo> builder)
    {
        builder.ToTable("PuestosTrabajo");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Activo).HasDefaultValue(true);
        builder.HasIndex(p => p.Nombre).IsUnique();
    }
}

public class AreaPuestoCatalogoConfiguration : IEntityTypeConfiguration<AreaPuestoCatalogo>
{
    public void Configure(EntityTypeBuilder<AreaPuestoCatalogo> builder)
    {
        builder.ToTable("AreasPuestosTrabajo");
        builder.HasKey(ap => ap.Id);
        builder.HasIndex(ap => new { ap.AreaId, ap.PuestoId }).IsUnique();

        builder.HasOne(ap => ap.Area)
            .WithMany(a => a.AreasPuestos)
            .HasForeignKey(ap => ap.AreaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ap => ap.Puesto)
            .WithMany(p => p.AreasPuestos)
            .HasForeignKey(ap => ap.PuestoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
