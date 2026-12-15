using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class PostulanteConfiguration : IEntityTypeConfiguration<Postulante>
{
    public void Configure(EntityTypeBuilder<Postulante> builder)
    {
        builder.ToTable("Postulantes");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Dni)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(p => p.Nombres)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(p => p.Apellidos)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(p => p.Email)
            .IsRequired()
            .HasMaxLength(180);

        builder.Property(p => p.Puesto)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.TipoPostulante).HasMaxLength(30);
        builder.Property(p => p.AreaTrabajo).HasMaxLength(150);
        builder.Property(p => p.FuenteReclutamiento).HasMaxLength(80);
        builder.Property(p => p.Modalidad).IsRequired().HasMaxLength(30).HasDefaultValue("Postulante");
        builder.Property(p => p.CodigoTrabajador).HasMaxLength(40);
        builder.Property(p => p.AreaDestino).HasMaxLength(150);
        builder.Property(p => p.PuestoDestino).HasMaxLength(150);

        builder.Property(p => p.ProcesoId)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(p => p.TokenAcceso)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Password)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(p => p.EstadoEnvioCorreo)
            .IsRequired()
            .HasMaxLength(30);

        builder.Ignore(p => p.NombreCompleto);

        builder.Property<string?>("DniActivo")
            .HasMaxLength(20)
            .HasComputedColumnSql("CASE WHEN `Activo` = 1 THEN `Dni` ELSE NULL END", stored: true);
        builder.HasIndex("DniActivo").IsUnique();

        builder.HasIndex(p => p.TokenAcceso)
            .IsUnique();
    }
}
