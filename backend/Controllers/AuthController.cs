using LoginApi.Modelos;
using LoginApi.Servicios;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LoginApi.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(ServicioAutenticacion autenticacion, IAntiforgery antifalsificacion) : ControllerBase
{
    public const string CookieXsrf = "__Host-Semana6.XSRF-TOKEN";
    public const string EncabezadoXsrf = "X-XSRF-TOKEN";

    [HttpGet("csrf")]
    public IActionResult ObtenerCsrf()
    {
        var tokens = antifalsificacion.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append(CookieXsrf, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
        return Ok(new { Token = tokens.RequestToken });
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> IniciarSesion(SolicitudLogin solicitud)
    {
        if (!await antifalsificacion.IsRequestValidAsync(HttpContext))
        {
            return StatusCode(403);
        }
        if (!autenticacion.CredencialesValidas(solicitud))
        {
            return Unauthorized();
        }

        return Ok(await autenticacion.IniciarSesionAsync(HttpContext));
    }

    [Authorize]
    [HttpGet("session")]
    public IActionResult ConsultarSesion()
    {
        var sesion = autenticacion.ConsultarSesion(User);
        return sesion is null ? Unauthorized() : Ok(sesion);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> CerrarSesion()
    {
        if (!await antifalsificacion.IsRequestValidAsync(HttpContext))
        {
            return StatusCode(403);
        }

        await autenticacion.CerrarSesionAsync(HttpContext);
        Response.Cookies.Delete(CookieXsrf, new CookieOptions
        {
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
        return Ok();
    }
}
