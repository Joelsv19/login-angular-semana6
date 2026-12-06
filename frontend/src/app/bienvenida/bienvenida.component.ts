import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-bienvenida',
  templateUrl: './bienvenida.component.html',
})
export class BienvenidaComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly cerrando = signal(false);
  protected readonly mensaje = signal('');

  protected salir(): void {
    if (this.cerrando()) {
      return;
    }
    this.cerrando.set(true);
    this.mensaje.set('');
    this.auth.cerrarSesion().pipe(finalize(() => this.cerrando.set(false))).subscribe({
      next: () => void this.router.navigateByUrl('/login', { replaceUrl: true }),
      error: (error: HttpErrorResponse) => {
        if (error.status !== 401) {
          this.mensaje.set('No se pudo cerrar sesión. Intenta nuevamente.');
        }
      },
    });
  }
}
