using API_CINE.Dtos;

namespace API_CINE.Middleware;

// ESCRIBE LOS 401 Y 403 CON EL MISMO FORMATO ( ErrorResponse )
public static class RespuestasSeguridad
{
    public static Task EscribirAsync(HttpContext contexto, int estado, string error, string mensaje)
    {
        ErrorResponse respuesta = new()
        {
            Estado = estado,
            Error = error,
            Mensaje = mensaje,
            Ruta = contexto.Request.Path
        };

        contexto.Response.StatusCode = estado;
        return contexto.Response.WriteAsJsonAsync(respuesta);
    }
}
