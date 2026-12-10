using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class EvaluacionAsignadaConfiguration : IEntityTypeConfiguration<EvaluacionAsignada>
{
    public void Configure(EntityTypeBuilder<EvaluacionAsignada> builder)
    {
        builder.ToTable("EvaluacionesAsignadas");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.CodigoPrueba)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.TituloPrueba)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.DescripcionPrueba)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.TipoPrueba)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Estado)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(30)
            .IsConcurrencyToken();

        builder.Property(e => e.FechaPausa).IsConcurrencyToken();
        builder.Property(e => e.SegundosPausados).IsConcurrencyToken();

        builder.Property(e => e.CondicionFin)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(e => e.RespuestasJson)
            .HasColumnType("longtext")
            .IsConcurrencyToken();

        builder.Property(e => e.ResultadoResumen)
            .HasMaxLength(500);

        builder.Ignore(e => e.SegundosRestantes);
        builder.Ignore(e => e.EstaVencida);

        builder.HasOne<Postulante>()
            .WithMany()
            .HasForeignKey(e => e.PostulanteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.PostulanteId, e.Estado });
    }
}
