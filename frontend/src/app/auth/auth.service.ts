import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, map, of, switchMap, tap } from 'rxjs';
import { RespuestaSesion, SolicitudLogin } from './auth.modelos';

const CLAVE_NOMBRE = 'nombreUsuario';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly nombreValidado = signal<string | null>(null);
  private readonly mensajeSesion = signal('');
  private temporizador?: number;
  private revision = 0;

  readonly aviso = this.mensajeSesion.asReadonly();

  get revisionSesion(): number {
    return this.revision;
  }

  get nombreParaMostrar(): string | null {
    const nombreServidor = this.nombreValidado();
    const nombreGuardado = localStorage.getItem(CLAVE_NOMBRE);
    return nombreGuardado === nombreServidor ? nombreGuardado : nombreServidor;
  }

  iniciarSesion(solicitud: SolicitudLogin) {
    this.mensajeSesion.set('');
    return this.http.get<void>('/api/auth/csrf').pipe(
      switchMap(() => this.http.post<RespuestaSesion>('/api/auth/login', solicitud)),
      tap((sesion) => {
        this.revision++;
        this.confirmarSesion(sesion);
      }),
    );
  }

  validarSesion() {
    const revision = this.revision;
    return this.http.get<RespuestaSesion>('/api/auth/session').pipe(
      map((sesion) => {
        if (revision !== this.revision) {
          return false;
        }
        this.confirmarSesion(sesion);
        return true;
      }),
      catchError((error: HttpErrorResponse) => {
        const aviso = error.status === 401
          ? 'La sesión ha expirado. Ingresa nuevamente.'
          : 'No se pudo comprobar la sesión. Intenta nuevamente.';
        this.rechazarSesion(revision, aviso);
        return of(false);
      }),
    );
  }

  cerrarSesion() {
    return this.http.get<void>('/api/auth/csrf').pipe(
      switchMap(() => this.http.post<void>('/api/auth/logout', null)),
      tap(() => this.limpiarSesion()),
    );
  }

  rechazarSesion(revision: number, aviso = 'La sesión ha expirado. Ingresa nuevamente.'): void {
    if (revision !== this.revision) {
      return;
    }

    const teniaSesion = this.nombreValidado() !== null;
    this.limpiarSesion();
    if (teniaSesion) {
      this.mensajeSesion.set(aviso);
      if (this.router.url.startsWith('/bienvenida')) {
        void this.router.navigateByUrl('/login', { replaceUrl: true });
      }
    }
  }

  private confirmarSesion(sesion: RespuestaSesion): void {
    this.nombreValidado.set(sesion.nombreUsuario);
    localStorage.setItem(CLAVE_NOMBRE, sesion.nombreUsuario);
    this.mensajeSesion.set('');
    window.clearTimeout(this.temporizador);
    this.temporizador = window.setTimeout(
      () => this.validarSesion().subscribe(),
      Math.max(500, sesion.milisegundosRestantes),
    );
  }

  private limpiarSesion(): void {
    this.revision++;
    window.clearTimeout(this.temporizador);
    localStorage.removeItem(CLAVE_NOMBRE);
    this.nombreValidado.set(null);
  }
}
