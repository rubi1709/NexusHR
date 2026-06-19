using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusHR.Data;
using NexusHR.Models;

namespace NexusHR.Controllers;

public class EmpleadosController : Controller
{
    private readonly ApplicationDbContext _context;

    public EmpleadosController(ApplicationDbContext context)
    {
        _context = context;
    }

    private bool TieneAcceso()
    {
        var rol = HttpContext.Session.GetString("UsuarioRol");
        return rol == "Administrador" || rol == "RH";
    }

    public async Task<IActionResult> Index()
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");
        var empleados = await _context.Empleados.ToListAsync();
        return View(empleados);
    }

    public IActionResult Create()
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");
        return View();
    }
    [HttpGet]
    public async Task<IActionResult> GetTotal()
    {
        var total = await _context.Empleados.CountAsync();
        return Json(total);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Empleado empleado)
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");

        if (ModelState.IsValid)
        {
            _context.Add(empleado);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Empleado registrado exitosamente";
            return RedirectToAction(nameof(Index));
        }
        return View(empleado);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");
        if (id == null) return NotFound();

        var empleado = await _context.Empleados.FindAsync(id);
        if (empleado == null) return NotFound();
        return View(empleado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Empleado empleado)
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");
        if (id != empleado.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(empleado);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Empleado actualizado exitosamente";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EmpleadoExists(empleado.Id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(empleado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TieneAcceso()) return RedirectToAction("Index", "Dashboard");

        var empleado = await _context.Empleados.FindAsync(id);
        if (empleado != null)
        {
            _context.Empleados.Remove(empleado);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Empleado eliminado exitosamente";
        }
        return RedirectToAction(nameof(Index));
    }

    private bool EmpleadoExists(int id)
    {
        return _context.Empleados.Any(e => e.Id == id);
    }
}