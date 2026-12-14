using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer.Configurations;

public class UsuarioRRHHConfiguration : IEntityTypeConfiguration<UsuarioRRHH>
{
    public void Configure(EntityTypeBuilder<UsuarioRRHH> builder)
    {
        builder.ToTable("UsuariosRRHH");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Username)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(u => u.Nombres)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(u => u.Email)
            .HasMaxLength(180);

        builder.Property(u => u.Password)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.Rol)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Activo)
            .HasDefaultValue(true);

        builder.HasIndex(u => u.Username)
            .IsUnique();
    }
}
