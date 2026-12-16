using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class CambioPuestoConfiguration : IEntityTypeConfiguration<CambioPuesto>
{
    public void Configure(EntityTypeBuilder<CambioPuesto> builder)
    {
        builder.ToTable("CambiosPuesto");

        builder.HasKey(c => c.PostulanteId);

        builder.Property(c => c.CodigoTrabajador)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(c => c.Motivo)
            .IsRequired()
            .HasMaxLength(100)
            .HasDefaultValue("Cambio de Puesto");

        builder.Property(c => c.AreaActual)
            .HasMaxLength(150);

        builder.Property(c => c.PuestoActual)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.AreaDestino)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.PuestoDestino)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.FechaRegistro)
            .IsRequired();

        builder.HasIndex(c => c.CodigoTrabajador);

        builder.HasOne(c => c.Postulante)
            .WithOne(p => p.CambioPuesto)
            .HasForeignKey<CambioPuesto>(c => c.PostulanteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
