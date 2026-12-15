import { Injectable } from '@angular/core';
import { API_URL } from './api';

export interface UsuarioSesion {
  usuarioId: string;
  nombre: string;
  email: string;
  rol: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly storageKey = 'despensa_usuario';
  private readonly apiUrl = API_URL;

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
    localStorage.setItem(this.storageKey, JSON.stringify(session));
    return session;
  }

  async logout(): Promise<void> {
    try {
      await fetch(`${this.apiUrl}/auth/logout`, {
        method: 'POST',
        credentials: 'include'
      });
    } finally {
      localStorage.removeItem(this.storageKey);
    }
  }

  async validarSesion(): Promise<boolean> {
    const response = await fetch(`${this.apiUrl}/auth/me`, { credentials: 'include' });
    if (!response.ok) {
      localStorage.removeItem(this.storageKey);
      return false;
    }
    return true;
  }

  getSession(): UsuarioSesion | null {
    const raw = localStorage.getItem(this.storageKey);
    if (!raw) {
      return null;
    }
    try {
      return JSON.parse(raw) as UsuarioSesion;
    } catch {
      return null;
    }
  }

  isAuthenticated(): boolean {
    return !!this.getSession();
  }
}
