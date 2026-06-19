using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusHR.Data;
using NexusHR.Models;

namespace NexusHR.Controllers;

public class VacacionesController : Controller
{
    private readonly ApplicationDbContext _context;

    public VacacionesController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string GetRol()
    {
        return HttpContext.Session.GetString("UsuarioRol") ?? "";
    }

    private int GetUsuarioId()
    {
        var id = HttpContext.Session.GetString("UsuarioId");
        return id != null ? int.Parse(id) : 0;
    }

    private async Task<Empleado?> GetEmpleadoActual()
    {
        var usuarioId = GetUsuarioId();
        return await _context.Empleados.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
    }

    public async Task<IActionResult> Index()
    {
        var rol = GetRol();
        var usuarioId = GetUsuarioId();
        var empleadoActual = await GetEmpleadoActual();

        List<SolicitudVacaciones> solicitudes = new();

        if (rol == "Administrador" || rol == "RH")
        {
            solicitudes = await _context.SolicitudesVacaciones
                .Include(s => s.Empleado)
                .Include(s => s.AprobadoPor)
                .OrderByDescending(s => s.FechaSolicitud)
                .ToListAsync();
        }
        else if (rol == "Supervisor")
        {
            var supervisor = await _context.Empleados
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            if (supervisor != null)
            {
                solicitudes = await _context.SolicitudesVacaciones
                    .Include(s => s.Empleado)
                    .Include(s => s.AprobadoPor)
                    .Where(s => s.Empleado != null && s.Empleado.Departamento == supervisor.Departamento)
                    .OrderByDescending(s => s.FechaSolicitud)
                    .ToListAsync();
            }
        }
        else if (rol == "Empleado")
        {
            if (empleadoActual != null)
            {
                solicitudes = await _context.SolicitudesVacaciones
                    .Include(s => s.Empleado)
                    .Include(s => s.AprobadoPor)
                    .Where(s => s.EmpleadoId == empleadoActual.Id)
                    .OrderByDescending(s => s.FechaSolicitud)
                    .ToListAsync();
            }
        }

        ViewBag.Rol = rol;
        ViewBag.EmpleadoActual = empleadoActual;
        return View(solicitudes);
    }

    public async Task<IActionResult> Solicitar()
    {
        var empleadoActual = await GetEmpleadoActual();
        if (empleadoActual == null)
        {
            TempData["Error"] = "No se encontró tu información de empleado";
            return RedirectToAction("Index", "Dashboard");
        }

        ViewBag.DiasDisponibles = empleadoActual.DiasVacacionesDisponibles;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Solicitar(DateTime fechaInicio, DateTime fechaFin, string? comentarios)
    {
        var empleadoActual = await GetEmpleadoActual();

        if (empleadoActual == null)
        {
            TempData["Error"] = "No se encontró tu información";
            return RedirectToAction("Index", "Dashboard");
        }

        if (fechaInicio < DateTime.Now.Date)
        {
            TempData["Error"] = "La fecha de inicio no puede ser anterior a hoy";
            return View();
        }

        if (fechaFin < fechaInicio)
        {
            TempData["Error"] = "La fecha de fin debe ser posterior a la fecha de inicio";
            return View();
        }

        var diasSolicitados = (fechaFin - fechaInicio).Days + 1;

        if (diasSolicitados > empleadoActual.DiasVacacionesDisponibles)
        {
            TempData["Error"] = $"No tienes suficientes días disponibles. Tienes {empleadoActual.DiasVacacionesDisponibles} días";
            ViewBag.DiasDisponibles = empleadoActual.DiasVacacionesDisponibles;
            return View();
        }

        var solicitud = new SolicitudVacaciones
        {
            EmpleadoId = empleadoActual.Id,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Estado = "Pendiente",
            Comentarios = comentarios,
            FechaSolicitud = DateTime.Now
        };

        _context.SolicitudesVacaciones.Add(solicitud);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Solicitud de vacaciones enviada correctamente";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> GetPendientes()
    {
        var total = await _context.SolicitudesVacaciones
            .Where(s => s.Estado == "Pendiente")
            .CountAsync();
        return Json(total);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int id)
    {
        var rol = GetRol();
        var usuarioId = GetUsuarioId();

        if (rol != "Administrador" && rol != "RH" && rol != "Supervisor")
        {
            TempData["Error"] = "No tienes permiso para aprobar vacaciones";
            return RedirectToAction(nameof(Index));
        }

        var solicitud = await _context.SolicitudesVacaciones
            .Include(s => s.Empleado)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (solicitud == null)
        {
            TempData["Error"] = "Solicitud no encontrada";
            return RedirectToAction(nameof(Index));
        }

        if (solicitud.Estado != "Pendiente")
        {
            TempData["Error"] = "Esta solicitud ya fue procesada";
            return RedirectToAction(nameof(Index));
        }

        if (rol == "Supervisor")
        {
            var supervisor = await _context.Empleados
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            if (supervisor == null || solicitud.Empleado?.Departamento != supervisor.Departamento)
            {
                TempData["Error"] = "No puedes aprobar vacaciones de empleados de otro departamento";
                return RedirectToAction(nameof(Index));
            }
        }

        var diasAprobados = (solicitud.FechaFin - solicitud.FechaInicio).Days + 1;

        if (solicitud.Empleado != null)
        {
            solicitud.Empleado.DiasVacacionesDisponibles -= diasAprobados;
        }

        solicitud.Estado = "Aprobado";
        solicitud.AprobadoPorId = usuarioId;
        solicitud.FechaRespuesta = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Solicitud aprobada correctamente";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id)
    {
        var rol = GetRol();
        var usuarioId = GetUsuarioId();

        if (rol != "Administrador" && rol != "RH" && rol != "Supervisor")
        {
            TempData["Error"] = "No tienes permiso para rechazar vacaciones";
            return RedirectToAction(nameof(Index));
        }

        var solicitud = await _context.SolicitudesVacaciones
            .Include(s => s.Empleado)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (solicitud == null)
        {
            TempData["Error"] = "Solicitud no encontrada";
            return RedirectToAction(nameof(Index));
        }

        if (solicitud.Estado != "Pendiente")
        {
            TempData["Error"] = "Esta solicitud ya fue procesada";
            return RedirectToAction(nameof(Index));
        }

        if (rol == "Supervisor")
        {
            var supervisor = await _context.Empleados
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            if (supervisor == null || solicitud.Empleado?.Departamento != supervisor.Departamento)
            {
                TempData["Error"] = "No puedes rechazar vacaciones de empleados de otro departamento";
                return RedirectToAction(nameof(Index));
            }
        }

        solicitud.Estado = "Rechazado";
        solicitud.AprobadoPorId = usuarioId;
        solicitud.FechaRespuesta = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Solicitud rechazada";

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Detalles(int id)
    {
        var solicitud = await _context.SolicitudesVacaciones
            .Include(s => s.Empleado)
            .Include(s => s.AprobadoPor)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (solicitud == null)
        {
            return NotFound();
        }

        return View(solicitud);
    }
}