using BackendRRHH.Domain.Enums;
using BackendRRHH.Domain.Exceptions;

namespace BackendRRHH.Domain.Entities;

public class EvaluacionAsignada
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PostulanteId { get; set; }
    public string CodigoPrueba { get; set; } = string.Empty;
    public string TituloPrueba { get; set; } = string.Empty;
    public string DescripcionPrueba { get; set; } = string.Empty;
    public TipoPrueba TipoPrueba { get; set; }
    public EstadoEvaluacion Estado { get; set; } = EstadoEvaluacion.Pendiente;
    public int MinutosDuracion { get; set; } = 20;
    public DateTime FechaAsignacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public DateTime? FechaPausa { get; set; }
    public double SegundosPausados { get; set; }
    public double MinutosUtilizados { get; set; }
    public CondicionCierre? CondicionFin { get; set; }
    public string? RespuestasJson { get; set; }
    public string? ResultadoResumen { get; set; }
    public int? PuntajeTotal { get; set; }

    public int SegundosRestantes
    {
        get
        {
            if (Estado == EstadoEvaluacion.Completado)
                return 0;

            if (Estado == EstadoEvaluacion.Pendiente || FechaInicio == null)
                return MinutosDuracion * 60;

            var tiempoTranscurrido = (FechaPausa ?? DateTime.UtcNow) - FechaInicio.Value - TimeSpan.FromSeconds(SegundosPausados);
            var tiempoTotal = TimeSpan.FromMinutes(MinutosDuracion);
            var restante = (int)(tiempoTotal - tiempoTranscurrido).TotalSeconds;

            return restante > 0 ? restante : 0;
        }
    }

    public bool EstaVencida => Estado == EstadoEvaluacion.EnCurso && SegundosRestantes <= 0;

    public void Iniciar()
    {
        if (Estado == EstadoEvaluacion.Completado)
            throw new DomainException("La prueba ya ha sido completada y no puede reiniciarse.");

        if (Estado == EstadoEvaluacion.Pendiente)
        {
            Estado = EstadoEvaluacion.EnCurso;
            FechaInicio = DateTime.UtcNow;
        }
    }

    public void GuardarAvance(string respuestasJson)
    {
        if (Estado == EstadoEvaluacion.Completado)
            throw new DomainException("No se pueden modificar las respuestas de una prueba completada.");

        if (EstaVencida)
        {
            Finalizar(Enums.CondicionCierre.PorVencimiento, respuestasJson);
            return;
        }

        RespuestasJson = respuestasJson;
    }

    public void Finalizar(CondicionCierre condicion, string? respuestasJson = null)
    {
        if (Estado == EstadoEvaluacion.Completado)
            return;

        if (respuestasJson != null)
            RespuestasJson = respuestasJson;

        Estado = EstadoEvaluacion.Completado;
        FechaFin = DateTime.UtcNow;
        CondicionFin = condicion;

        if (FechaInicio.HasValue)
        {
            MinutosUtilizados = Math.Round(Math.Clamp(((FechaPausa ?? FechaFin.Value) - FechaInicio.Value).TotalSeconds - SegundosPausados, 0, MinutosDuracion * 60) / 60, 2);
        }
    }
}
