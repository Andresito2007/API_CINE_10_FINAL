using Microsoft.EntityFrameworkCore;
using API_CINE.Data;
using API_CINE.Models;

namespace API_CINE.Repository;

public class ClienteRepository(AppDbContext _contexto) : IClienteRepository
{

    public async Task<List<Cliente>> ObtenerTodosAsync()
    {
        return await _contexto.Clientes.ToListAsync();
    }

    public async Task<Cliente?> ObtenerPorIdAsync(int id)
    {
        return await _contexto.Clientes.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Cliente?> ObtenerPorUsuarioIdAsync(string usuarioId)
        => await _contexto.Clientes.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

    public async Task<bool> ExisteDniAsync(string dni)
        => await _contexto.Clientes.AnyAsync(c => c.Dni == dni);

    public async Task AgregarAsync(Cliente cliente)
    {
        _contexto.Clientes.Add(cliente);
        await _contexto.SaveChangesAsync();
    }

    public async Task ActualizarAsync(Cliente cliente)
    {
        _contexto.Clientes.Update(cliente);
        await _contexto.SaveChangesAsync();
    }

    public async Task EliminarAsync(Cliente cliente)
    {
        _contexto.Clientes.Remove(cliente);
        await _contexto.SaveChangesAsync();
    }
}
