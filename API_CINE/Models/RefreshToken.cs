namespace API_CINE.Models;

// REFRESH TOKEN
public class RefreshToken
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = "";
    public string TokenHash { get; set; } = "";   
    public DateTime Expira { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime? RevocadoEn { get; set; }     // NULL = ACTIVO

    public bool EstaRevocado => RevocadoEn != null;   // SOLO GET : EF NO LO MAPEA
    public bool EstaExpirado => DateTime.UtcNow >= Expira;
}
