using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusHR.Data;
using NexusHR.Models;

namespace NexusHR.Controllers;

public class UsuariosController : Controller
{
    private readonly ApplicationDbContext _context;

    public UsuariosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Verificar si es Administrador
    private bool EsAdmin()
    {
        var rol = HttpContext.Session.GetString("UsuarioRol");
        return rol == "Administrador";
    }

    // ============================================
    // LISTAR USUARIOS - Solo Admin
    // ============================================
    public async Task<IActionResult> Index()
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");

        var usuarios = await _context.Usuarios.ToListAsync();
        return View(usuarios);
    }

    // ============================================
    // CREAR USUARIO - Solo Admin
    // ============================================
    public IActionResult Create()
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Usuario usuario)
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");

        if (ModelState.IsValid)
        {
            // Verificar que el email no exista
            var existe = await _context.Usuarios
                .AnyAsync(u => u.Email == usuario.Email);

            if (existe)
            {
                ModelState.AddModelError("Email", "Este email ya está registrado");
                return View(usuario);
            }

            _context.Add(usuario);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Usuario creado exitosamente";
            return RedirectToAction(nameof(Index));
        }
        return View(usuario);
    }

    // ============================================
    // ELIMINAR USUARIO - Solo Admin
    // ============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario != null)
        {
            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Usuario eliminado";
        }
        return RedirectToAction(nameof(Index));
    }

    // ============================================
    // EDITAR ROL DE USUARIO - Solo Admin
    // ============================================
    public async Task<IActionResult> Edit(int? id)
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");

        if (id == null) return NotFound();

        var usuario = await _context.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound();

        return View(usuario);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Usuario usuario)
    {
        if (!EsAdmin()) return RedirectToAction("Index", "Dashboard");

        if (id != usuario.Id) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(usuario);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Usuario actualizado";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Usuarios.Any(e => e.Id == id))
                    return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(usuario);
    }
}