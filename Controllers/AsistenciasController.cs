using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusHR.Data;
using NexusHR.Models;

namespace NexusHR.Controllers;

public class AsistenciasController : Controller
{
    private readonly ApplicationDbContext _context;

    public AsistenciasController(ApplicationDbContext context)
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
        if (usuarioId == 0) return null; // ← CORREGIDO: evitar null
        return await _context.Empleados
            .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
    }

    // ============================================
    // VISTA PRINCIPAL - CALENDARIO DE ASISTENCIAS
    // ============================================
    public async Task<IActionResult> Index(int? mes, int? año, string? departamento)
    {
        var rol = GetRol();
        var usuarioId = GetUsuarioId();
        var empleadoActual = await GetEmpleadoActual();

        var fechaActual = DateTime.Now;
        var mesSeleccionado = mes ?? fechaActual.Month;
        var añoSeleccionado = año ?? fechaActual.Year;

        // Obtener lista de departamentos para el filtro
        var departamentos = await _context.Empleados
            .Select(e => e.Departamento)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        // Construir consulta base
        var query = _context.Asistencias
            .Include(a => a.Empleado)
            .Where(a => a.Fecha.Month == mesSeleccionado && a.Fecha.Year == añoSeleccionado);

        // Filtrar por rol
        if (rol == "Empleado" && empleadoActual != null)
        {
            query = query.Where(a => a.EmpleadoId == empleadoActual.Id);
        }
        else if (rol == "Supervisor")
        {
            var supervisor = await _context.Empleados
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

            if (supervisor != null)
            {
                query = query.Where(a => a.Empleado != null && a.Empleado.Departamento == supervisor.Departamento);
            }
        }
        else if (!string.IsNullOrEmpty(departamento) && (rol == "Administrador" || rol == "RH"))
        {
            query = query.Where(a => a.Empleado != null && a.Empleado.Departamento == departamento);
        }

        var asistencias = await query
            .OrderBy(a => a.Fecha)
            .ThenBy(a => a.Empleado.NombreCompleto)
            .ToListAsync();

        // Agrupar por día para el calendario
        var asistenciasPorDia = asistencias
            .GroupBy(a => a.Fecha.Day)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Obtener días del mes
        var diasDelMes = Enumerable.Range(1, DateTime.DaysInMonth(añoSeleccionado, mesSeleccionado))
            .Select(d => new DateTime(añoSeleccionado, mesSeleccionado, d))
            .ToList();

        // Obtener nombre del empleado si es empleado
        string nombreEmpleado = "Todos los empleados";
        if (rol == "Empleado" && empleadoActual != null)
        {
            nombreEmpleado = empleadoActual.NombreCompleto;
        }

        // Calcular estadísticas
        var totalRegistros = asistencias.Count;
        var totalEntradas = asistencias.Count;
        var totalSalidas = asistencias.Count(a => a.HoraSalida.HasValue);
        var diasLaborales = diasDelMes.Count(d => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday);
        var diasConAsistencia = asistenciasPorDia.Count;

        // Para el empleado, mostrar sus días disponibles
        int diasDisponibles = 0;
        if (empleadoActual != null)
        {
            diasDisponibles = empleadoActual.DiasVacacionesDisponibles;
        }

        ViewBag.Mes = mesSeleccionado;
        ViewBag.Año = añoSeleccionado;
        ViewBag.NombreMes = new DateTime(añoSeleccionado, mesSeleccionado, 1).ToString("MMMM yyyy");
        ViewBag.DiasDelMes = diasDelMes;
        ViewBag.AsistenciasPorDia = asistenciasPorDia;
        ViewBag.NombreEmpleado = nombreEmpleado;
        ViewBag.Rol = rol;
        ViewBag.TodasAsistencias = asistencias;
        ViewBag.Departamentos = departamentos;
        ViewBag.DepartamentoSeleccionado = departamento;
        ViewBag.TotalRegistros = totalRegistros;
        ViewBag.TotalEntradas = totalEntradas;
        ViewBag.TotalSalidas = totalSalidas;
        ViewBag.DiasConAsistencia = diasConAsistencia;
        ViewBag.DiasLaborales = diasLaborales;
        ViewBag.DiasDisponibles = diasDisponibles;
        ViewBag.EmpleadoActual = empleadoActual;

        return View();
    }

    // ============================================
    // REGISTRAR ENTRADA - SOLO EMPLEADO
    // ============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarEntrada()
    {
        var empleado = await GetEmpleadoActual();

        if (empleado == null)
        {
            TempData["Error"] = "No se encontró tu información de empleado";
            return RedirectToAction(nameof(Index));
        }

        var yaRegistrado = await _context.Asistencias
            .AnyAsync(a => a.EmpleadoId == empleado.Id && a.Fecha == DateTime.Now.Date);

        if (yaRegistrado)
        {
            TempData["Error"] = "⚠️ Ya registraste tu entrada hoy";
            return RedirectToAction(nameof(Index));
        }

        var asistencia = new Asistencia
        {
            EmpleadoId = empleado.Id,
            Fecha = DateTime.Now.Date,
            HoraEntrada = DateTime.Now.TimeOfDay
        };

        _context.Asistencias.Add(asistencia);
        await _context.SaveChangesAsync();

        TempData["Success"] = "✅ Entrada registrada exitosamente a las " + DateTime.Now.ToString("HH:mm");
        return RedirectToAction(nameof(Index));
    }

    // ============================================
    // REGISTRAR SALIDA
    // ============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarSalida(int id)
    {
        var rol = GetRol();
        var empleado = await GetEmpleadoActual();

        var asistencia = await _context.Asistencias
            .Include(a => a.Empleado)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asistencia == null)
        {
            TempData["Error"] = "Asistencia no encontrada";
            return RedirectToAction(nameof(Index));
        }

        if (rol == "Empleado" && asistencia.EmpleadoId != empleado?.Id)
        {
            TempData["Error"] = "No puedes registrar salida de otro empleado";
            return RedirectToAction(nameof(Index));
        }

        if (asistencia.HoraSalida.HasValue)
        {
            TempData["Error"] = "⚠️ Ya registraste tu salida";
            return RedirectToAction(nameof(Index));
        }

        asistencia.HoraSalida = DateTime.Now.TimeOfDay;
        await _context.SaveChangesAsync();

        TempData["Success"] = "✅ Salida registrada exitosamente a las " + DateTime.Now.ToString("HH:mm");
        return RedirectToAction(nameof(Index));
    }

    // ============================================
    // DETALLE DEL DÍA
    // ============================================
    public async Task<IActionResult> DetallesDia(int dia, int mes, int año)
    {
        var rol = GetRol();
        var usuarioId = GetUsuarioId();
        var fecha = new DateTime(año, mes, dia);

        var query = _context.Asistencias
            .Include(a => a.Empleado)
            .Where(a => a.Fecha == fecha);

        if (rol == "Empleado")
        {
            var empleado = await GetEmpleadoActual();
            if (empleado != null)
            {
                query = query.Where(a => a.EmpleadoId == empleado.Id);
            }
        }
        else if (rol == "Supervisor")
        {
            var supervisor = await _context.Empleados
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
            if (supervisor != null)
            {
                query = query.Where(a => a.Empleado != null && a.Empleado.Departamento == supervisor.Departamento);
            }
        }

        var asistencias = await query
            .OrderBy(a => a.Empleado.NombreCompleto)
            .ToListAsync();

        ViewBag.Fecha = fecha;
        ViewBag.Dia = dia;
        ViewBag.Mes = mes;
        ViewBag.Año = año;
        ViewBag.Rol = rol;
        ViewBag.NombreDia = fecha.ToString("dddd, dd 'de' MMMM 'de' yyyy");

        return View(asistencias);
    }
}