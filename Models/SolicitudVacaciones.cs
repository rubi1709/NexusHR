using System.ComponentModel.DataAnnotations.Schema;

namespace NexusHR.Models;

public class SolicitudVacaciones
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Estado { get; set; } = "Pendiente"; // Pendiente, Aprobado, Rechazado
    public string? Comentarios { get; set; }
    public DateTime FechaSolicitud { get; set; } = DateTime.Now;
    public DateTime? FechaRespuesta { get; set; }
    public int? AprobadoPorId { get; set; }

    // Propiedades de navegación
    [ForeignKey("EmpleadoId")]
    public virtual Empleado? Empleado { get; set; }

    [ForeignKey("AprobadoPorId")]
    public virtual Usuario? AprobadoPor { get; set; }
}