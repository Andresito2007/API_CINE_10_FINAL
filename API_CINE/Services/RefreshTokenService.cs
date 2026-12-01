using System.Security.Cryptography;
using System.Text;
using API_CINE.Exceptions;
using API_CINE.Models;
using API_CINE.Repository;

namespace API_CINE.Services;

// LOGICA DE REFRESH TOKENS : EN LA BD SOLO SE GUARDA EL HASH SHA-256, NUNCA EL TOKEN REAL
public class ServicioRefreshToken(IRefreshTokenRepository repositorio, IConfiguration configuracion)
{
    public static string Hashear(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // EL TOKEN EN TEXTO PLANO SOLO SE DEVUELVE AQUI
    public async Task<(string Token, DateTime Expira)> CrearAsync(string usuarioId)
    {
        string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        DateTime ahora = DateTime.UtcNow;
        DateTime expira = ahora.AddDays(int.Parse(configuracion["Jwt:DiasRefreshToken"]!));

        await repositorio.AgregarAsync(new RefreshToken
        {
            UsuarioId = usuarioId,
            TokenHash = Hashear(token),
            CreadoEn = ahora,
            Expira = expira
        });

        return (token, expira);
    }

    // VALIDA Y REVOCA ( ROTACION ) ; DEVUELVE EL ID DEL USUARIO
    public async Task<string> ConsumirAsync(string token)
    {
        RefreshToken? guardado = await repositorio.ObtenerPorHashAsync(Hashear(token));
        if (guardado == null || guardado.EstaRevocado || guardado.EstaExpirado)
        {
            throw new RefreshTokenInvalidoException();
        }

        guardado.RevocadoEn = DateTime.UtcNow;
        await repositorio.GuardarAsync();
        return guardado.UsuarioId;
    }

    public async Task RevocarAsync(string token)
    {
        RefreshToken? guardado = await repositorio.ObtenerPorHashAsync(Hashear(token));
        if (guardado is { EstaRevocado: false })
        {
            guardado.RevocadoEn = DateTime.UtcNow;
            await repositorio.GuardarAsync();
        }
        // SI NO EXISTE, LOGOUT IGUAL RESPONDE 204 ( NO REVELAMOS NADA )
    }
}
