import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
})
export class LoginComponent {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder).nonNullable;

  protected readonly formulario = this.formBuilder.group({
    nombreUsuario: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(64)]],
    clave: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(128)]],
  });
  protected readonly enviando = signal(false);
  protected readonly mensaje = signal('');

  protected ingresar(): void {
    if (this.formulario.invalid || this.enviando()) {
      return;
    }

    this.mensaje.set('');
    this.enviando.set(true);
    this.auth.iniciarSesion(this.formulario.getRawValue()).pipe(
      finalize(() => this.enviando.set(false)),
    ).subscribe({
      next: () => {
        this.formulario.controls.clave.reset();
        void this.router.navigateByUrl('/bienvenida', { replaceUrl: true });
      },
      error: (error: HttpErrorResponse) => {
        switch (error.status) {
          case 400:
            this.mensaje.set('Revisa el usuario y la contraseña.');
            break;
          case 401:
            this.mensaje.set('Usuario o contraseña incorrectos.');
            break;
          case 429:
            this.mensaje.set('Realizaste demasiados intentos. Espera un minuto y vuelve a intentar.');
            break;
          default:
            this.mensaje.set('No se pudo iniciar sesión. Intenta nuevamente.');
        }
      },
    });
  }
}
