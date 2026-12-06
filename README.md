# Login con Angular y .NET

**Joel Solano** · UNIANDES · Ingeniería en Software · Sexto nivel

Aplicaciones Web · Ing. Luis Llerena · Semana 6 - Tarea 1

## Descripción

Esta práctica consiste en un inicio de sesión con Angular y .NET. La aplicación guarda el nombre del usuario en `localStorage` y comprueba la sesión desde el servidor.

## Tecnologías utilizadas

Angular 21, TypeScript, HTML5 y CSS3 en el frontend, con Reactive Forms y `HttpClient`. El backend usa ASP.NET Core Web API con C#, .NET 10 y autenticación mediante cookies.

## Funcionamiento

- La API comprueba la contraseña de la cuenta de demostración con un hash PBKDF2. Permite hasta ocho intentos de inicio de sesión por minuto desde una misma dirección IP.
- Al iniciar sesión, el servidor genera un ticket nuevo y conserva la sesión en memoria. La cookie `__Host-Semana6.Auth` usa `HttpOnly`, `Secure` y `SameSite=Strict`. La sesión dura 20 minutos y también termina al reiniciar el backend.
- Angular guarda solo `nombreUsuario` en `localStorage` para mostrarlo. El guard consulta al backend al recargar o entrar a `/bienvenida`. Si se cambia el valor guardado, la aplicación muestra el nombre confirmado por el servidor.
- Los POST de login y logout usan el encabezado `X-XSRF-TOKEN` que Angular obtiene de una cookie antifalsificación independiente. Al cerrar o expirar la sesión, Angular borra el nombre y vuelve al formulario. El cierre revoca el ticket en el servidor.

## Cómo ejecutar

Necesitas Node.js 24, el SDK de .NET 10 y PowerShell 7 para los comandos de ejemplo. Desde la raíz del repositorio ejecuta:

```powershell
cd frontend
npm ci
npm run build
cd ../backend
dotnet dev-certs https --trust
Read-Host 'Contraseña de demostración (12 a 128 caracteres)' -MaskInput |
  dotnet run --no-launch-profile -- --configurar-demo
dotnet run --launch-profile https
```

Abre [https://localhost:7266](https://localhost:7266) e inicia sesión como `estudiante` con la contraseña que elegiste. El comando guarda el hash en `backend/appsettings.Demo.json`, un archivo local ignorado por Git. Ejecuta de nuevo el comando de configuración y reinicia la API si quieres cambiar la contraseña.

Si tienes el SDK de .NET 10 en una carpeta local, usa la ruta a ese `dotnet.exe` en los comandos de .NET.

Kestrel sirve la compilación de Angular y la API desde el mismo origen HTTPS. Las llamadas usan rutas relativas `/api/...`. Si editas Angular, puedes ejecutar `npm start` en `frontend` para recompilar al guardar y recargar en la misma dirección.

## Estructura del proyecto

- `frontend/` contiene las pantallas, las rutas, el servicio, el guard y el interceptor de Angular.
- `backend/` contiene el controlador, los modelos, la validación de credenciales y las sesiones en memoria.
- `pruebas/` contiene la colección Postman y las solicitudes HTTP. `demostracion/` contiene el recorrido grabado en Edge.

## Pruebas

Importa [la colección Postman](pruebas/Semana6.postman_collection.json). Con la API iniciada, crea un entorno local con la variable `clave` y ejecuta la colección en orden con un almacén de cookies limpio para `localhost`. Si cambiaste el usuario, ajusta `nombreUsuario` en el mismo entorno. También puedes ejecutar [auth.http](pruebas/auth.http) con REST Client, con `SEMANA6_CLAVE_JSON` definida en el entorno de VS Code como una cadena JSON (con sus comillas) y el almacén de cookies activo.

La colección pasó 15 comprobaciones sobre 11 solicitudes. En Edge se verificaron el login, la recarga, la protección de `/bienvenida`, el nombre en `localStorage`, las cookies HTTPS y el cierre. También se comprobó el rechazo de tickets revocados, la expiración y el reintento después del límite. Para repetir la prueba de expiración, reinicia la API con `$env:Sesion__DuracionSegundos = '5'`, inicia sesión y espera cinco segundos.

## Demostración

![Inicio de sesión, bienvenida y cierre de sesión en Microsoft Edge](demostracion/login.gif)
