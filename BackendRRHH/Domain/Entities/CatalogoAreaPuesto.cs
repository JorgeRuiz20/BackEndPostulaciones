namespace BackendRRHH.Domain.Entities;

public class AreaTrabajoCatalogo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public ICollection<AreaPuestoCatalogo> AreasPuestos { get; set; } = new List<AreaPuestoCatalogo>();
}

public class PuestoTrabajoCatalogo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public ICollection<AreaPuestoCatalogo> AreasPuestos { get; set; } = new List<AreaPuestoCatalogo>();
}

public class AreaPuestoCatalogo
{
    public int Id { get; set; }
    public int AreaId { get; set; }
    public AreaTrabajoCatalogo Area { get; set; } = null!;
    public int PuestoId { get; set; }
    public PuestoTrabajoCatalogo Puesto { get; set; } = null!;
}
