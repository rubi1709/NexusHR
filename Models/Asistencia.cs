using System.ComponentModel.DataAnnotations.Schema;

namespace NexusHR.Models;

public class Asistencia
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now.Date;
    public TimeSpan HoraEntrada { get; set; }
    public TimeSpan? HoraSalida { get; set; }

    // Propiedad de navegación (esto es lo que faltaba)
    [ForeignKey("EmpleadoId")]
    public virtual Empleado? Empleado { get; set; }
}