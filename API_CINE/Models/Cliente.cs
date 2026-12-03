
namespace API_CINE.Models;

using System.Text.Json.Serialization;

public class Cliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Dni { get; set; } = "";
    public string Email { get; set; } = "";

    public string? Telefono { get; set; }

    // ID DEL USUARIO DE EF , DUEÑO DE ESTE CLIENTE
    public string? UsuarioId { get; set; }

    // PARA QUE PUEDA IGNORAR ESTA PROPIEDAD DE NAVEGACION
    [JsonIgnore]
    public List<Ticket> Tickets { get; private set; } = [];

    public Cliente() { }

    public Cliente(int id, string nombre, string dni, string email)
    {
        Id = id;
        Nombre = nombre;
        Dni = dni;
        Email = email;
    }
}
