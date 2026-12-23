using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class SolicitudPostulacionConfiguration : IEntityTypeConfiguration<SolicitudPostulacion>
{
    public void Configure(EntityTypeBuilder<SolicitudPostulacion> builder)
    {
        builder.ToTable("SolicitudesPostulacion");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Dni).IsRequired().HasMaxLength(20);
        builder.Property(s => s.Nombres).IsRequired().HasMaxLength(120);
        builder.Property(s => s.Apellidos).IsRequired().HasMaxLength(120);
        builder.Property(s => s.Email).IsRequired().HasMaxLength(180);
        builder.Property(s => s.Genero).HasMaxLength(20);
        builder.Property(s => s.TipoPostulante).IsRequired().HasMaxLength(30);
        builder.Property(s => s.AreaTrabajo).IsRequired().HasMaxLength(150);
        builder.Property(s => s.Puesto).IsRequired().HasMaxLength(150);
        builder.Property(s => s.FuenteReclutamiento).IsRequired().HasMaxLength(80);
        builder.Property(s => s.Estado).IsRequired().HasMaxLength(20).HasDefaultValue("Pendiente");
        builder.Property(s => s.MotivoRechazo).HasMaxLength(600);
        builder.Property(s => s.RevisadoPorNombre).HasMaxLength(160);

        builder.Ignore(s => s.NombreCompleto);

        builder.HasIndex(s => new { s.Dni, s.Estado });
        builder.HasIndex(s => s.FechaSolicitud);
    }
}
