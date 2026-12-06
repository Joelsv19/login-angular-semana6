using System.Security.Claims;
using System.Text.Json;
using LoginApi.Modelos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LoginApi.Servicios;

public sealed class ServicioAutenticacion(IConfiguration configuracion, IMemoryCache sesiones)
{
    public const string CookieSesion = "__Host-Semana6.Auth";
    private const string Esquema = CookieAuthenticationDefaults.AuthenticationScheme;

    private readonly string nombre = configuracion["Demo:NombreUsuario"]!;
    private readonly string hashClave = configuracion["Demo:HashClave"]!;
    private readonly TimeSpan duracion = TimeSpan.FromSeconds(configuracion.GetValue<int>("Sesion:DuracionSegundos"));
    private static readonly PasswordHasher<string> Hasher = new(Options.Create(new PasswordHasherOptions
    {
        IterationCount = 250_000
    }));

    public static bool ConfigurarCuenta(string carpeta, string nombreUsuario)
    {
        var clave = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(clave) || clave.Length is < 12 or > 128)
        {
            Console.Error.WriteLine("La clave de demostración debe tener entre 12 y 128 caracteres.");
            return false;
        }

        var configuracion = new { Demo = new { NombreUsuario = nombreUsuario, HashClave = Hasher.HashPassword(nombreUsuario, clave) } };
        var json = JsonSerializer.Serialize(configuracion, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(carpeta, "appsettings.Demo.json"), json);
        Console.WriteLine($"Cuenta local configurada para {nombreUsuario}.");
        return true;
    }

    public bool CredencialesValidas(SolicitudLogin solicitud)
    {
        var resultado = Hasher.VerifyHashedPassword(nombre, hashClave, solicitud.Clave);
        return resultado != PasswordVerificationResult.Failed &&
            string.Equals(solicitud.NombreUsuario.Trim(), nombre, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<RespuestaSesion> IniciarSesionAsync(HttpContext contexto)
    {
        RevocarSesion(contexto.User);
        var idSesion = Guid.NewGuid().ToString("N");
        var vence = DateTimeOffset.UtcNow.Add(duracion);
        sesiones.Set(idSesion, vence, vence);

        var identidad = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, idSesion), new Claim(ClaimTypes.Name, nombre)], Esquema);
        await contexto.SignInAsync(Esquema, new ClaimsPrincipal(identidad), new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = vence
        });
        return new RespuestaSesion(nombre, MilisegundosRestantes(vence));
    }

    public RespuestaSesion? ConsultarSesion(ClaimsPrincipal usuario)
    {
        var idSesion = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (idSesion is null || !sesiones.TryGetValue(idSesion, out DateTimeOffset vence))
        {
            return null;
        }

        var restantes = MilisegundosRestantes(vence);
        return restantes > 0 ? new RespuestaSesion(usuario.Identity!.Name!, restantes) : null;
    }

    public async Task CerrarSesionAsync(HttpContext contexto)
    {
        RevocarSesion(contexto.User);
        await contexto.SignOutAsync(Esquema);
    }

    private void RevocarSesion(ClaimsPrincipal usuario)
    {
        var idSesion = usuario.FindFirstValue(ClaimTypes.NameIdentifier);
        if (idSesion is not null)
        {
            sesiones.Remove(idSesion);
        }
    }

    private static long MilisegundosRestantes(DateTimeOffset vence) =>
        (long)Math.Ceiling((vence - DateTimeOffset.UtcNow).TotalMilliseconds);
}
