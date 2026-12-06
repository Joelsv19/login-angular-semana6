import { Routes } from '@angular/router';
import { requiereSesion, entrarSinSesion } from './auth/auth.guard';
import { BienvenidaComponent } from './bienvenida/bienvenida.component';
import { LoginComponent } from './login/login.component';

export const rutas: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: LoginComponent, canActivate: [entrarSinSesion], title: 'Inicio de sesión' },
  { path: 'bienvenida', component: BienvenidaComponent, canActivate: [requiereSesion], title: 'Bienvenida' },
  { path: '**', redirectTo: 'login' },
];
