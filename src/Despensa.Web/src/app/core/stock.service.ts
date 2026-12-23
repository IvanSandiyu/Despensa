import { Injectable } from '@angular/core';
import { API_URL } from './api';

export type TipoMovimientoStock = 'Entrada' | 'Salida' | 'Merma' | 'Conteo';

export interface MovimientoStockApi {
  id: string;
  fechaUtc: string;
  productoId: string;
  producto: string;
  tipo: TipoMovimientoStock;
  cantidad: number;
  motivo: string;
  origen: string;
}

export interface ResumenStockApi {
  movimientosHoy: number;
  entradasHoy: number;
  salidasHoy: number;
}

export interface PaginaResultadoStock<T> {
  items: T[];
  total: number;
  pagina: number;
  tamanoPagina: number;
  totalPaginas: number;
}

export interface RegistrarAjusteStockPayload {
  productoId: string;
  tipo: TipoMovimientoStock;
  cantidad: number;
  motivo: string | null;
}

export interface ConsultaMovimientosStock {
  busqueda?: string;
  tipo?: TipoMovimientoStock | 'Todos';
  pagina?: number;
  tamanoPagina?: number;
}

@Injectable({ providedIn: 'root' })
export class StockService {
  private readonly baseUrl = `${API_URL}/stock`;

  async listarMovimientos(
    consulta: ConsultaMovimientosStock = {}
  ): Promise<PaginaResultadoStock<MovimientoStockApi>> {
    const params = new URLSearchParams();

    if (consulta.busqueda?.trim()) {
      params.set('busqueda', consulta.busqueda.trim());
    }

    if (consulta.tipo && consulta.tipo !== 'Todos') {
      params.set('tipo', consulta.tipo);
    }

    params.set('pagina', String(consulta.pagina ?? 1));
    params.set('tamanoPagina', String(consulta.tamanoPagina ?? 25));

    return this.solicitar<PaginaResultadoStock<MovimientoStockApi>>(
      `${this.baseUrl}/movimientos?${params.toString()}`,
      { method: 'GET' }
    );
  }

  async obtenerResumen(): Promise<ResumenStockApi> {
    return this.solicitar<ResumenStockApi>(`${this.baseUrl}/resumen`, { method: 'GET' });
  }

  async registrarAjuste(payload: RegistrarAjusteStockPayload): Promise<MovimientoStockApi> {
    return this.solicitar<MovimientoStockApi>(`${this.baseUrl}/ajustes`, {
      method: 'POST',
      body: JSON.stringify(payload)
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

      if (response.status === 403) {
        throw new Error('No tenés permisos para realizar esta operación (requiere rol Admin).');
      }

      const error = await response.json().catch(() => null);
      throw new Error(error?.message ?? 'No se pudo completar la operación.');
    }

    return (await response.json()) as T;
  }
}
