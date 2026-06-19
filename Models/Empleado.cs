namespace NexusHR.Models;

public class Empleado
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string Puesto { get; set; } = "";
    public string Departamento { get; set; } = "";
    public DateTime FechaContratacion { get; set; } = DateTime.Now;
    public int DiasVacacionesDisponibles { get; set; } = 12;

    // Relación con Usuario (para que cada empleado tenga un usuario)
    public int? UsuarioId { get; set; }
    public virtual Usuario? Usuario { get; set; }

    // Relación con Supervisor (el supervisor que aprueba sus vacaciones)
    public int? SupervisorId { get; set; }
    public virtual Empleado? Supervisor { get; set; }

    // Propiedades de navegación inversas
    public virtual ICollection<Asistencia>? Asistencias { get; set; }
    public virtual ICollection<SolicitudVacaciones>? SolicitudesVacaciones { get; set; }
    public virtual ICollection<Empleado>? EmpleadosACargo { get; set; }
}