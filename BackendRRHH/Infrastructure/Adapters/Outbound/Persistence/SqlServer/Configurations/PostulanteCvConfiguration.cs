using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class PostulanteCvConfiguration : IEntityTypeConfiguration<PostulanteCv>
{
    public void Configure(EntityTypeBuilder<PostulanteCv> builder)
    {
        builder.ToTable("postulantescv");
        builder.HasKey(x => x.PostulanteId);
        builder.Property(x => x.NombreArchivo).HasMaxLength(255).IsRequired();
        builder.Property(x => x.TipoMime).HasMaxLength(120).IsRequired();
        builder.Property(x => x.TamanoBytes).IsRequired();
        builder.Property(x => x.Contenido).HasColumnType("LONGBLOB").IsRequired();
        builder.Property(x => x.FechaSubida).IsRequired();
    }
}
