using Microsoft.AspNetCore.Mvc;
using Reservas.Abstracciones;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

public class ReservasController : Controller
{
    private readonly IServicioReservas _servicio;
    private readonly IRepositorioSalas _repoSalas;

    public ReservasController(IServicioReservas servicio, IRepositorioSalas repoSalas)
    {
        _servicio = servicio;
        _repoSalas = repoSalas;
    }

    public IActionResult Index() => View(Mapear(_servicio.MisReservas(User.Identity!.Name!)));

    [HttpGet]
    public IActionResult Crear(int? salaId)
    {
        ViewBag.Salas = _repoSalas.ObtenerTodas().Where(s => s.Activa).ToList();
        var inicio = DateTime.Now.AddDays(1).Date.AddHours(9);
        return View(new Reserva { SalaId = salaId ?? 0, Inicio = inicio, Fin = inicio.AddHours(1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Crear(Reserva reserva)
    {
        try
        {
            _servicio.Crear(reserva.SalaId, reserva.Inicio, reserva.Fin, reserva.Motivo, User.Identity!.Name!);
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Salas = _repoSalas.ObtenerTodas().Where(s => s.Activa).ToList();
            return View(reserva);
        }

        TempData["Exito"] = "Reserva creada.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Detalle(int id)
    {
        try
        {
            var reserva = _servicio.Obtener(id, User.Identity!.Name!, User.IsInRole("Admin"));
            return View(MapearUna(reserva));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancelar(int id)
    {
        try
        {
            _servicio.Cancelar(id, User.Identity!.Name!, User.IsInRole("Admin"));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }

        TempData["Exito"] = "Reserva cancelada.";
        return RedirectToAction(nameof(Index));
    }

    private ReservaVm MapearUna(Reserva r)
    {
        var sala = _repoSalas.ObtenerPorId(r.SalaId);
        return new ReservaVm
        {
            Id = r.Id,
            SalaNombre = sala?.Nombre ?? "Sala desconocida",
            UsuarioCorreo = r.UsuarioCorreo,
            Inicio = r.Inicio,
            Fin = r.Fin,
            Motivo = r.Motivo,
            Estado = r.Estado.ToString()
        };
    }

    private List<ReservaVm> Mapear(IEnumerable<Reserva> reservas) => reservas.Select(MapearUna).ToList();
}
