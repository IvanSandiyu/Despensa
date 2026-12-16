import { Injectable } from '@angular/core';
import { API_URL } from './api';

export type TipoMovimientoFiado = 'VentaFiada' | 'Pago' | 'AnulacionVenta' | 'Condonacion';
export type MedioPagoFiado = 'Efectivo' | 'Tarjeta' | 'Transferencia';

export const MEDIOS_PAGO_FIADO: MedioPagoFiado[] = ['Efectivo', 'Tarjeta', 'Transferencia'];

export interface ClienteFiadoApi {
  id: string;
  nombre: string;
  telefono: string | null;
  deuda: number;
  fechaVencimiento: string | null;
  activo: boolean;
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string;
}

export interface MovimientoFiadoApi {
  id: string;
  clienteFiadoId: string;
  clienteNombre: string;
  ventaId: string | null;
  tipo: TipoMovimientoFiado;
  monto: number;
  fechaUtc: string;
}

export interface ClienteFiadoPayload {
  nombre: string;
  telefono: string | null;
}

export interface RegistrarPagoFiadoPayload {
  monto: number;
  medioPago: MedioPagoFiado;
}

export interface PagoFiadoApi {
  cliente: ClienteFiadoApi;
  movimiento: MovimientoFiadoApi;
}

@Injectable({ providedIn: 'root' })
export class FiadoService {
  private readonly baseUrl = `${API_URL}/fiado`;

  async listarClientes(): Promise<ClienteFiadoApi[]> {
    return this.solicitar<ClienteFiadoApi[]>(`${this.baseUrl}/clientes`, { method: 'GET' });
  }

  async crearCliente(payload: ClienteFiadoPayload): Promise<ClienteFiadoApi> {
    return this.solicitar<ClienteFiadoApi>(`${this.baseUrl}/clientes`, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async actualizarCliente(id: string, payload: ClienteFiadoPayload): Promise<ClienteFiadoApi> {
    return this.solicitar<ClienteFiadoApi>(`${this.baseUrl}/clientes/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload)
    });
  }

  async cambiarEstado(id: string, activo: boolean): Promise<ClienteFiadoApi> {
    return this.solicitar<ClienteFiadoApi>(`${this.baseUrl}/clientes/${id}/estado`, {
      method: 'PATCH',
      body: JSON.stringify({ activo })
    });
  }

  async registrarPago(
    clienteId: string,
    payload: RegistrarPagoFiadoPayload
  ): Promise<PagoFiadoApi> {
    return this.solicitar<PagoFiadoApi>(`${this.baseUrl}/clientes/${clienteId}/pagos`, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  async condonarDeuda(clienteId: string): Promise<PagoFiadoApi> {
    return this.solicitar<PagoFiadoApi>(`${this.baseUrl}/clientes/${clienteId}/condonar`, {
      method: 'POST',
      body: JSON.stringify({})
    });
  }

  async listarMovimientos(): Promise<MovimientoFiadoApi[]> {
    return this.solicitar<MovimientoFiadoApi[]>(`${this.baseUrl}/movimientos`, { method: 'GET' });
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
