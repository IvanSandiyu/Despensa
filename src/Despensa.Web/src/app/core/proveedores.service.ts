import { Injectable } from '@angular/core';
import { API_URL } from './api';

export interface ProveedorApi {
  id: string;
  nombre: string;
  rubro: string | null;
  contacto: string | null;
  telefono: string | null;
  activo: boolean;
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string;
}

export interface ProveedorPayload {
  nombre: string;
  rubro: string | null;
  contacto: string | null;
  telefono: string | null;
}

@Injectable({ providedIn: 'root' })
export class ProveedoresService {
  private readonly baseUrl = `${API_URL}/proveedores`;

  async listar(): Promise<ProveedorApi[]> {
    return this.solicitar<ProveedorApi[]>(this.baseUrl, { method: 'GET' });
  }

  async crear(payload: ProveedorPayload): Promise<ProveedorApi> {
    return this.solicitar<ProveedorApi>(this.baseUrl, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async actualizar(id: string, payload: ProveedorPayload): Promise<ProveedorApi> {
    return this.solicitar<ProveedorApi>(`${this.baseUrl}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload)
    });
  }

  async cambiarEstado(id: string, activo: boolean): Promise<ProveedorApi> {
    return this.solicitar<ProveedorApi>(`${this.baseUrl}/${id}/estado`, {
      method: 'PATCH',
      body: JSON.stringify({ activo })
    });
  }

  private async solicitar<T>(url: string, init: RequestInit): Promise<T> {
    const headers: Record<string, string> = {};
    if (init.body) {
      headers['Content-Type'] = 'application/json';
    }

    const response = await fetch(url, {
      ...init,
      credentials: 'include',
      headers: { ...headers, ...(init.headers ?? {}) }
    });

    if (!response.ok) {
      if (response.status === 401) {
        throw new Error('Tu sesión expiró. Volvé a iniciar sesión.');
      }

      const error = await response.json().catch(() => null);
      throw new Error(error?.message ?? 'No se pudo completar la operación.');
    }

    return (await response.json()) as T;
  }
}
