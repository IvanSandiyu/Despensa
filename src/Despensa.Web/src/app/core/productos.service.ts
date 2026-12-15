import { Injectable } from '@angular/core';
import { API_URL } from './api';

export type TipoVenta = 'Unidad' | 'Peso';

export interface ProductoApi {
  id: string;
  nombre: string;
  codigoBarras: string | null;
  categoria: string;
  precio: number;
  tipoVenta: TipoVenta;
  stock: number;
  stockMinimo: number;
  activo: boolean;
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string;
}

export interface ProductoPayload {
  nombre: string;
  codigoBarras: string | null;
  categoria: string;
  precio: number;
  tipoVenta: TipoVenta;
  stockMinimo: number;
}

export interface CrearProductoPayload extends ProductoPayload {
  stockInicial: number;
}

export const CATEGORIAS_PRODUCTO = [
  'Almacén',
  'Bebidas',
  'Lácteos',
  'Fiambrería',
  'Limpieza',
  'Panadería'
] as const;

@Injectable({ providedIn: 'root' })
export class ProductosService {
  private readonly baseUrl = `${API_URL}/productos`;

  async listar(): Promise<ProductoApi[]> {
    return this.solicitar<ProductoApi[]>(this.baseUrl, { method: 'GET' });
  }

  async crear(payload: CrearProductoPayload): Promise<ProductoApi> {
    return this.solicitar<ProductoApi>(this.baseUrl, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async actualizar(id: string, payload: ProductoPayload): Promise<ProductoApi> {
    return this.solicitar<ProductoApi>(`${this.baseUrl}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload)
    });
  }

  async cambiarEstado(id: string, activo: boolean): Promise<ProductoApi> {
    return this.solicitar<ProductoApi>(`${this.baseUrl}/${id}/estado`, {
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
