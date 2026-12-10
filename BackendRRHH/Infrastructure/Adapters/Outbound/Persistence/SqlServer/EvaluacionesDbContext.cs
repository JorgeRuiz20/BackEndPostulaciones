using BackendRRHH.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendRRHH.Infrastructure.Adapters.Outbound.Persistence.SqlServer;

public class EvaluacionesDbContext : DbContext
{
    public EvaluacionesDbContext(DbContextOptions<EvaluacionesDbContext> options)
        : base(options)
    {
    }

    public DbSet<Postulante> Postulantes => Set<Postulante>();
    public DbSet<EvaluacionAsignada> EvaluacionesAsignadas => Set<EvaluacionAsignada>();
    public DbSet<UsuarioRRHH> UsuariosRRHH => Set<UsuarioRRHH>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EvaluacionesDbContext).Assembly);
    }
}
