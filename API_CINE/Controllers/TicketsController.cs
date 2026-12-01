using API_CINE.Dtos;
using API_CINE.Models;
using API_CINE.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_CINE.Controllers;

// EL CONTROLLER SOLO RECIBE LA PETICION Y DELEGA : LA LOGICA DE NEGOCIO VIVE EN EL SERVICIO

[ApiController]
[Route("api/tickets")]
[Authorize]

public class TicketsController : ControllerBase
{
    private ITicketService _service;

    // INYECCION DE DEPENDENCIAS : .NET ENTREGA LA IMPLEMENTACION REGISTRADA EN Program.cs ( TicketService )
    public TicketsController(ITicketService service)
    {
        _service = service;
    }

    // QUIEN HACE LA PETICION : SE ARMA CON LOS CLAIMS DEL TOKEN ( ID DEL USUARIO Y SI ES ADMIN )
    private UsuarioActual Actual => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        User.IsInRole("admin"));

    [HttpGet]

    [Authorize(Roles = "admin,usuario")]

    public async Task<ActionResult<List<Ticket>>> ObtenerTodos()
    {
        return Ok(await _service.ObtenerTodosAsync(Actual));
    }

    [HttpGet("{id}")]

    [Authorize(Roles = "admin,usuario")]
    public async Task<ActionResult<Ticket>> ObtenerPorId(int id)
    {
        return Ok(await _service.ObtenerPorIdAsync(id, Actual));
    }

    [HttpGet("{id}/ticketscliente")]

    [Authorize(Roles = "admin,usuario")]
    public async Task<ActionResult<List<Ticket>>> ListarTicketsDeCliente (int id)
    {
        return Ok(await _service.ListarTicketsDeClienteAsync(id, Actual));

    }

    [HttpPost]

    [Authorize(Roles = "admin")]
    public async Task<ActionResult<Ticket>> Crear(TicketRequestDto dto)
    {
        Ticket creado = await _service.CrearAsync(dto);
        return CreatedAtAction("ObtenerPorId", new { id = creado.Id }, creado);
    }

    [HttpPut("{id}")]

    [Authorize(Roles = "admin")]
    public async Task<ActionResult<Ticket>> Actualizar(int id, TicketRequestDto dto)
    {
        return Ok(await _service.ActualizarAsync(id, dto));
    }

    [HttpDelete("{id}")]

    [Authorize(Roles = "admin")]

    public async Task<IActionResult> Eliminar(int id)
    {
        await _service.EliminarAsync(id);

        return NoContent();
    }
}
