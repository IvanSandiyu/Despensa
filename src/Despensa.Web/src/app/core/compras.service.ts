import { Injectable } from '@angular/core';
import { API_URL } from './api';
import { TipoVenta } from './productos.service';

export type EstadoCompra = 'Recibida' | 'Pendiente';

export interface CompraLineaApi {
  productoId: string;
  nombreProducto: string;
  tipoVenta: TipoVenta;
  precioUnitario: number;
  cantidad: number;
  esCaja: boolean;
  unidadesPorCaja: number | null;
  cantidadEnUnidades: number;
  subtotal: number;
}

export interface CompraApi {
  id: string;
  numero: number;
  numeroInterno: string;
  fechaUtc: string;
  proveedorId: string;
  proveedorNombre: string;
  comprobante: string | null;
  estado: EstadoCompra;
  total: number;
  cantidadItems: number;
  fechaRecepcionUtc: string | null;
  lineas: CompraLineaApi[];
}

export interface CrearCompraLineaPayload {
  productoId: string;
  cantidad: number;
  precioUnitario: number;
  esCaja: boolean;
  unidadesPorCaja: number | null;
}

export interface CrearCompraPayload {
  proveedorId: string;
  comprobante: string | null;
  lineas: CrearCompraLineaPayload[];
  recibirAhora: boolean;
}

@Injectable({ providedIn: 'root' })
export class ComprasService {
  private readonly baseUrl = `${API_URL}/compras`;

  async listar(): Promise<CompraApi[]> {
    return this.solicitar<CompraApi[]>(this.baseUrl, { method: 'GET' });
  }

  async crear(payload: CrearCompraPayload): Promise<CompraApi> {
    return this.solicitar<CompraApi>(this.baseUrl, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async recibir(id: string): Promise<CompraApi> {
    return this.solicitar<CompraApi>(`${this.baseUrl}/${id}/recibir`, { method: 'POST' });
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
