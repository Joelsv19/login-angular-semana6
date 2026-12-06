import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { Component } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter, RouterOutlet } from '@angular/router';
import { rutas } from './app/app.routes';
import { authInterceptor } from './app/auth/auth.interceptor';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<main><router-outlet /></main>',
})
class App {}

bootstrapApplication(App, {
  providers: [
    provideRouter(rutas),
    provideHttpClient(
      withXsrfConfiguration({ cookieName: '__Host-Semana6.XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' }),
      withInterceptors([authInterceptor]),
    ),
  ],
}).catch((error: unknown) => console.error(error));
