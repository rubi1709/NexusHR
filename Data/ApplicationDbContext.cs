using Microsoft.EntityFrameworkCore;
using NexusHR.Models;

namespace NexusHR.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Empleado> Empleados { get; set; }
    public DbSet<Asistencia> Asistencias { get; set; }
    public DbSet<SolicitudVacaciones> SolicitudesVacaciones { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ============================================
        // CONFIGURACIÓN DE RELACIONES
        // ============================================

        modelBuilder.Entity<Empleado>()
            .HasOne(e => e.Usuario)
            .WithOne()
            .HasForeignKey<Empleado>(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Empleado>()
            .HasOne(e => e.Supervisor)
            .WithMany(e => e.EmpleadosACargo)
            .HasForeignKey(e => e.SupervisorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Asistencia>()
            .HasOne(a => a.Empleado)
            .WithMany(e => e.Asistencias)
            .HasForeignKey(a => a.EmpleadoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SolicitudVacaciones>()
            .HasOne(s => s.Empleado)
            .WithMany(e => e.SolicitudesVacaciones)
            .HasForeignKey(s => s.EmpleadoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SolicitudVacaciones>()
            .HasOne(s => s.AprobadoPor)
            .WithMany()
            .HasForeignKey(s => s.AprobadoPorId)
            .OnDelete(DeleteBehavior.SetNull);

        // ============================================
        // DATOS DE PRUEBA - USUARIOS
        // ============================================
        modelBuilder.Entity<Usuario>().HasData(
            new Usuario { Id = 1, Nombre = "Admin", Email = "admin@nexushr.com", Contraseña = "admin123", Rol = "Administrador" },
            new Usuario { Id = 2, Nombre = "Recursos Humanos", Email = "rh@nexushr.com", Contraseña = "rh123", Rol = "RH" },
            new Usuario { Id = 3, Nombre = "María López", Email = "supervisor@nexushr.com", Contraseña = "sup123", Rol = "Supervisor" },
            new Usuario { Id = 4, Nombre = "Yael Cruz", Email = "yael@nexushr.com", Contraseña = "emp123", Rol = "Empleado" }
        );

        // ============================================
        // DATOS DE PRUEBA - EMPLEADOS
        // ============================================
        modelBuilder.Entity<Empleado>().HasData(
            new Empleado
            {
                Id = 1,
                NombreCompleto = "Yael Cruz",
                Puesto = "Desarrollador",
                Departamento = "TI",
                FechaContratacion = new DateTime(2023, 1, 15),
                DiasVacacionesDisponibles = 12,
                UsuarioId = 4,
                SupervisorId = 2
            },
            new Empleado
            {
                Id = 2,
                NombreCompleto = "María López",
                Puesto = "Supervisora",
                Departamento = "TI",
                FechaContratacion = new DateTime(2022, 6, 10),
                DiasVacacionesDisponibles = 15,
                UsuarioId = 3,
                SupervisorId = null
            }
        );

        // ============================================
        // ÍNDICES
        // ============================================
        modelBuilder.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Empleado>().HasIndex(e => e.Departamento);
        modelBuilder.Entity<Asistencia>().HasIndex(a => a.Fecha);
        modelBuilder.Entity<SolicitudVacaciones>().HasIndex(s => s.Estado);
    }
}