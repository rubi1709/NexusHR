using Microsoft.AspNetCore.Mvc;

namespace NexusHR.Controllers;

public class DashboardController : Controller
{
    public IActionResult Index()
    {
        var nombre = HttpContext.Session.GetString("UsuarioNombre");
        var rol = HttpContext.Session.GetString("UsuarioRol");

        if (string.IsNullOrEmpty(rol))
        {
            return RedirectToAction("Index", "Login");
        }

        ViewBag.Nombre = nombre;
        ViewBag.Rol = rol;
        return View();
    }
}