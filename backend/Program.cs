using System.Threading.RateLimiting;
using LoginApi.Controllers;
using LoginApi.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var carpetaBackend = builder.Environment.ContentRootPath;
builder.Configuration.AddJsonFile("appsettings.Demo.json", optional: true, reloadOnChange: false);
builder.Configuration.AddEnvironmentVariables();

var nombreUsuario = builder.Configuration["Demo:NombreUsuario"]?.Trim();
if (string.IsNullOrEmpty(nombreUsuario) || nombreUsuario.Length > 64)
{
    Console.Error.WriteLine("Configura un nombre de demostración de hasta 64 caracteres.");
    return 1;
}
builder.Configuration["Demo:NombreUsuario"] = nombreUsuario;

if (args.Contains("--configurar-demo"))
{
    return ServicioAutenticacion.ConfigurarCuenta(carpetaBackend, nombreUsuario) ? 0 : 1;
}

var hashClave = builder.Configuration["Demo:HashClave"];
if (string.IsNullOrWhiteSpace(hashClave) || !Convert.TryFromBase64String(hashClave, new byte[128], out _))
{
    Console.Error.WriteLine("Configura la cuenta local con --configurar-demo antes de iniciar la API.");
    return 1;
}

var duracion = builder.Configuration.GetValue<int>("Sesion:DuracionSegundos");
if (duracion is < 1 or > 3600)
{
    Console.Error.WriteLine("La duración de la sesión debe estar entre 1 y 3600 segundos.");
    return 1;
}

var carpetaAngular = Path.GetFullPath(Path.Combine(carpetaBackend, "..", "frontend", "dist", "login-angular-semana6", "browser"));
if (!File.Exists(Path.Combine(carpetaAngular, "index.html")))
{
    Console.Error.WriteLine("Compila Angular con npm run build antes de iniciar la API.");
    return 1;
}

using var archivos = new PhysicalFileProvider(carpetaAngular);
var archivosAngular = new StaticFileOptions { FileProvider = archivos };
builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ServicioAutenticacion>();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddAntiforgery(opciones =>
{
    opciones.HeaderName = AuthController.EncabezadoXsrf;
    opciones.Cookie.Name = "__Host-Semana6.Antiforgery";
    opciones.Cookie.Path = "/";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(opciones =>
{
    opciones.Cookie.Name = ServicioAutenticacion.CookieSesion;
    opciones.Cookie.Path = "/";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
    opciones.ExpireTimeSpan = TimeSpan.FromSeconds(duracion);
    opciones.SlidingExpiration = false;
    opciones.Events.OnValidatePrincipal = async contexto =>
    {
        var servicio = contexto.HttpContext.RequestServices.GetRequiredService<ServicioAutenticacion>();
        if (servicio.ConsultarSesion(contexto.Principal!) is null)
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync();
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(opciones =>
{
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opciones.AddPolicy("login", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(1)
        }));
    opciones.OnRejected = (contexto, _) =>
    {
        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            contexto.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString();
        }
        return ValueTask.CompletedTask;
    };
});

var app = builder.Build();
app.UseStaticFiles(archivosAngular);
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallback("/api/{**ruta}", () => Results.NotFound());
app.MapFallbackToFile("index.html", archivosAngular);
app.Run();
return 0;
