using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusHR.Data;

namespace NexusHR.Controllers;

public class ReportesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportesController(ApplicationDbContext context)
    {
        _context = context;
    }
    public IActionResult Index()
    {
        return View();
    }

    // ============================================
    // REPORTE DE EMPLEADOS - HTML (se convierte a PDF con el navegador)
    // ============================================
    public async Task<IActionResult> EmpleadosPDF()
    {
        var empleados = await _context.Empleados
            .OrderBy(e => e.NombreCompleto)
            .ToListAsync();

        ViewBag.Empleados = empleados;
        ViewBag.Fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        return View();
    }

    // ============================================
    // REPORTE DE EMPLEADOS - EXCEL
    // ============================================
    public async Task<IActionResult> EmpleadosExcel()
    {
        var empleados = await _context.Empleados
            .OrderBy(e => e.NombreCompleto)
            .ToListAsync();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Empleados");

            worksheet.Cell(1, 1).Value = "ID";
            worksheet.Cell(1, 2).Value = "Nombre Completo";
            worksheet.Cell(1, 3).Value = "Puesto";
            worksheet.Cell(1, 4).Value = "Departamento";
            worksheet.Cell(1, 5).Value = "Fecha Contratación";
            worksheet.Cell(1, 6).Value = "Días Vacaciones";

            var headerRange = worksheet.Range(1, 1, 1, 6);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

            int row = 2;
            foreach (var e in empleados)
            {
                worksheet.Cell(row, 1).Value = e.Id;
                worksheet.Cell(row, 2).Value = e.NombreCompleto;
                worksheet.Cell(row, 3).Value = e.Puesto;
                worksheet.Cell(row, 4).Value = e.Departamento;
                worksheet.Cell(row, 5).Value = e.FechaContratacion.ToString("dd/MM/yyyy");
                worksheet.Cell(row, 6).Value = e.DiasVacacionesDisponibles;
                row++;
            }

            worksheet.Columns().AdjustToContents();

            var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Reporte_Empleados_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
    }

    // ============================================
    // REPORTE DE ASISTENCIAS - HTML (se convierte a PDF con el navegador)
    // ============================================
    public async Task<IActionResult> AsistenciasPDF(DateTime? fechaInicio, DateTime? fechaFin)
    {
        var inicio = fechaInicio ?? DateTime.Now.AddDays(-30);
        var fin = fechaFin ?? DateTime.Now;

        var asistencias = await _context.Asistencias
            .Include(a => a.Empleado)
            .Where(a => a.Fecha >= inicio.Date && a.Fecha <= fin.Date)
            .OrderBy(a => a.Fecha)
            .ToListAsync();

        ViewBag.Asistencias = asistencias;
        ViewBag.FechaInicio = inicio.ToString("dd/MM/yyyy");
        ViewBag.FechaFin = fin.ToString("dd/MM/yyyy");
        ViewBag.Fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        return View();
    }

    // ============================================
    // REPORTE DE ASISTENCIAS - EXCEL
    // ============================================
    public async Task<IActionResult> AsistenciasExcel(DateTime? fechaInicio, DateTime? fechaFin)
    {
        var inicio = fechaInicio ?? DateTime.Now.AddDays(-30);
        var fin = fechaFin ?? DateTime.Now;

        var asistencias = await _context.Asistencias
            .Include(a => a.Empleado)
            .Where(a => a.Fecha >= inicio.Date && a.Fecha <= fin.Date)
            .OrderBy(a => a.Fecha)
            .ToListAsync();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Asistencias");

            worksheet.Cell(1, 1).Value = "ID";
            worksheet.Cell(1, 2).Value = "Empleado";
            worksheet.Cell(1, 3).Value = "Fecha";
            worksheet.Cell(1, 4).Value = "Entrada";
            worksheet.Cell(1, 5).Value = "Salida";
            worksheet.Cell(1, 6).Value = "Horas";

            var headerRange = worksheet.Range(1, 1, 1, 6);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGreen;

            int row = 2;
            foreach (var a in asistencias)
            {
                var horas = a.HoraSalida.HasValue ? (a.HoraSalida.Value - a.HoraEntrada) : TimeSpan.Zero;
                worksheet.Cell(row, 1).Value = a.Id;
                worksheet.Cell(row, 2).Value = a.Empleado?.NombreCompleto ?? "N/A";
                worksheet.Cell(row, 3).Value = a.Fecha.ToString("dd/MM/yyyy");
                worksheet.Cell(row, 4).Value = a.HoraEntrada.ToString(@"hh\:mm");
                worksheet.Cell(row, 5).Value = a.HoraSalida?.ToString(@"hh\:mm") ?? "--:--";
                worksheet.Cell(row, 6).Value = a.HoraSalida.HasValue ? horas.ToString(@"hh\:mm") : "--:--";
                row++;
            }

            worksheet.Columns().AdjustToContents();

            var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Reporte_Asistencias_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
    }

    // ============================================
    // REPORTE DE VACACIONES - HTML (se convierte a PDF con el navegador)
    // ============================================
    public async Task<IActionResult> VacacionesPDF()
    {
        var solicitudes = await _context.SolicitudesVacaciones
            .Include(s => s.Empleado)
            .Include(s => s.AprobadoPor)
            .OrderByDescending(s => s.FechaSolicitud)
            .ToListAsync();

        ViewBag.Solicitudes = solicitudes;
        ViewBag.Fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        return View();
    }

    // ============================================
    // REPORTE DE VACACIONES - EXCEL
    // ============================================
    public async Task<IActionResult> VacacionesExcel()
    {
        var solicitudes = await _context.SolicitudesVacaciones
            .Include(s => s.Empleado)
            .Include(s => s.AprobadoPor)
            .OrderByDescending(s => s.FechaSolicitud)
            .ToListAsync();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Vacaciones");

            worksheet.Cell(1, 1).Value = "ID";
            worksheet.Cell(1, 2).Value = "Empleado";
            worksheet.Cell(1, 3).Value = "Departamento";
            worksheet.Cell(1, 4).Value = "Fecha Solicitud";
            worksheet.Cell(1, 5).Value = "Inicio";
            worksheet.Cell(1, 6).Value = "Fin";
            worksheet.Cell(1, 7).Value = "Días";
            worksheet.Cell(1, 8).Value = "Estado";
            worksheet.Cell(1, 9).Value = "Aprobado por";

            var headerRange = worksheet.Range(1, 1, 1, 9);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightYellow;

            int row = 2;
            foreach (var s in solicitudes)
            {
                var dias = (s.FechaFin - s.FechaInicio).Days + 1;
                worksheet.Cell(row, 1).Value = s.Id;
                worksheet.Cell(row, 2).Value = s.Empleado?.NombreCompleto ?? "N/A";
                worksheet.Cell(row, 3).Value = s.Empleado?.Departamento ?? "N/A";
                worksheet.Cell(row, 4).Value = s.FechaSolicitud.ToString("dd/MM/yyyy");
                worksheet.Cell(row, 5).Value = s.FechaInicio.ToString("dd/MM/yyyy");
                worksheet.Cell(row, 6).Value = s.FechaFin.ToString("dd/MM/yyyy");
                worksheet.Cell(row, 7).Value = dias;
                worksheet.Cell(row, 8).Value = s.Estado;
                worksheet.Cell(row, 9).Value = s.AprobadoPor?.Nombre ?? "--";
                row++;
            }

            worksheet.Columns().AdjustToContents();

            var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Reporte_Vacaciones_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
    }
}