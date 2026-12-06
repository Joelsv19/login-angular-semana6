using System.ComponentModel.DataAnnotations;

namespace LoginApi.Modelos;

public sealed record SolicitudLogin(
    [Required, StringLength(64)] string NombreUsuario,
    [Required, StringLength(128)] string Clave);

public sealed record RespuestaSesion(string NombreUsuario, long MilisegundosRestantes);
