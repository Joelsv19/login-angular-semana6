export interface SolicitudLogin {
  nombreUsuario: string;
  clave: string;
}

export interface RespuestaSesion {
  nombreUsuario: string;
  milisegundosRestantes: number;
}
