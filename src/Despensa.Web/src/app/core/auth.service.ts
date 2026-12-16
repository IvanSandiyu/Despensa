import { Injectable, signal } from '@angular/core';
import { API_URL } from './api';

export interface UsuarioSesion {
  usuarioId: string;
  nombre: string;
  email: string;
  rol: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = API_URL;
  private readonly sessionSignal = signal<UsuarioSesion | null>(null);
  readonly session = this.sessionSignal.asReadonly();

  async login(usuario: string, password: string): Promise<UsuarioSesion> {
    const response = await fetch(`${this.apiUrl}/auth/login`, {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ usuario, password })
    });

    if (!response.ok) {
      const error = await response.json().catch(() => null);
      throw new Error(error?.message ?? 'No se pudo iniciar sesión.');
    }

    const session = (await response.json()) as UsuarioSesion;
    this.sessionSignal.set(session);
    return session;
  }

  async logout(): Promise<void> {
    try {
      await fetch(`${this.apiUrl}/auth/logout`, {
        method: 'POST',
        credentials: 'include'
      });
    } finally {
      this.sessionSignal.set(null);
    }
  }

  async validarSesion(): Promise<boolean> {
    const response = await fetch(`${this.apiUrl}/auth/me`, { credentials: 'include' });
    if (!response.ok) {
      this.sessionSignal.set(null);
      return false;
    }

    const session = (await response.json()) as UsuarioSesion;
    this.sessionSignal.set(session);
    return true;
  }

  getSession(): UsuarioSesion | null {
    return this.sessionSignal();
  }

  isAuthenticated(): boolean {
    return !!this.sessionSignal();
  }
}
