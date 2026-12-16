import { Injectable } from '@angular/core';
import { API_URL } from './api';
import { TipoVenta } from './productos.service';

export type MedioPago = 'Efectivo' | 'Tarjeta' | 'Transferencia' | 'Fiado';
export type EstadoVenta = 'Cobrada' | 'Anulada';

export const MEDIOS_PAGO: MedioPago[] = ['Efectivo', 'Tarjeta', 'Transferencia', 'Fiado'];

export interface VentaLineaApi {
  productoId: string;
  nombreProducto: string;
  tipoVenta: TipoVenta;
  precioUnitario: number;
  cantidad: number;
  subtotal: number;
}

export interface VentaApi {
  id: string;
  numero: number;
  numeroComprobante: string;
  fechaUtc: string;
  cliente: string;
  clienteFiadoId: string | null;
  medioPago: MedioPago;
  estado: EstadoVenta;
  total: number;
  cantidadItems: number;
  fechaAnulacionUtc: string | null;
  lineas: VentaLineaApi[];
}

export interface CrearVentaLineaPayload {
  productoId: string;
  cantidad: number;
}

export interface CrearVentaPayload {
  cliente: string | null;
  clienteFiadoId: string | null;
  medioPago: MedioPago;
  lineas: CrearVentaLineaPayload[];
}

@Injectable({ providedIn: 'root' })
export class VentasService {
  private readonly baseUrl = `${API_URL}/ventas`;

  async listar(): Promise<VentaApi[]> {
    return this.solicitar<VentaApi[]>(this.baseUrl, { method: 'GET' });
  }

  async crear(payload: CrearVentaPayload): Promise<VentaApi> {
    return this.solicitar<VentaApi>(this.baseUrl, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async anular(id: string): Promise<VentaApi> {
    return this.solicitar<VentaApi>(`${this.baseUrl}/${id}/anular`, {
      method: 'POST'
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
