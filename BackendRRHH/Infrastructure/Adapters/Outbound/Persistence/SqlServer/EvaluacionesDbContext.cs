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
    public DbSet<PostulanteCv> PostulantesCv => Set<PostulanteCv>();
    public DbSet<CambioPuesto> CambiosPuesto => Set<CambioPuesto>();
    public DbSet<EvaluacionAsignada> EvaluacionesAsignadas => Set<EvaluacionAsignada>();
    public DbSet<UsuarioRRHH> UsuariosRRHH => Set<UsuarioRRHH>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AreaTrabajoCatalogo> AreasTrabajo => Set<AreaTrabajoCatalogo>();
    public DbSet<PuestoTrabajoCatalogo> PuestosTrabajo => Set<PuestoTrabajoCatalogo>();
    public DbSet<AreaPuestoCatalogo> AreasPuestosTrabajo => Set<AreaPuestoCatalogo>();
    public DbSet<SolicitudPostulacion> SolicitudesPostulacion => Set<SolicitudPostulacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EvaluacionesDbContext).Assembly);
    }
}
