import { Injectable } from '@angular/core';
import { API_URL } from './api';

export interface VentasResumen {
  cantidadHoy: number;
  totalHoy: number;
  ticketPromedioHoy: number;
  cantidadSemana: number;
  totalSemana: number;
  cantidadMes: number;
  totalMes: number;
  totalHistorico: number;
  ventasAnuladas: number;
}

export interface InventarioResumen {
  productosActivos: number;
  productosInactivos: number;
  productosBajoStock: number;
  productosSinStock: number;
  valorVentaInventario: number;
  valorCostoInventario: number;
  gananciaPotencialInventario: number;
}

export interface FiadoResumen {
  clientesActivos: number;
  clientesConDeuda: number;
  deudaTotal: number;
}

export interface VentaMedioPagoResumen {
  medioPago: string;
  cantidad: number;
  total: number;
}

export interface VentaDiariaResumen {
  fecha: string;
  cantidad: number;
  total: number;
}

export interface ProductoVendidoResumen {
  productoId: string;
  nombre: string;
  cantidadVendida: number;
  totalVendido: number;
}

export interface ProductoBajoStockResumen {
  productoId: string;
  nombre: string;
  categoria: string;
  stockActual: number;
  stockMinimo: number;
}

export interface VentaRecienteResumen {
  id: string;
  numeroComprobante: string;
  fechaUtc: string;
  cliente: string;
  medioPago: string;
  estado: string;
  total: number;
  cantidadItems: number;
}

export interface ResumenNegocio {
  generadoUtc: string;
  ventas: VentasResumen;
  inventario: InventarioResumen;
  fiado: FiadoResumen;
  ventasPorMedioPago: VentaMedioPagoResumen[];
  ventasUltimos7Dias: VentaDiariaResumen[];
  productosMasVendidos: ProductoVendidoResumen[];
  productosBajoStock: ProductoBajoStockResumen[];
  ventasRecientes: VentaRecienteResumen[];
}

@Injectable({ providedIn: 'root' })
export class ReportesService {
  private readonly baseUrl = `${API_URL}/reportes`;

  async obtenerResumen(): Promise<ResumenNegocio> {
    const response = await fetch(`${this.baseUrl}/resumen`, {
      method: 'GET',
      credentials: 'include'
    });

    if (!response.ok) {
      if (response.status === 401) {
        throw new Error('Tu sesión expiró. Volvé a iniciar sesión.');
      }

      const error = await response.json().catch(() => null);
      throw new Error(error?.message ?? 'No se pudo cargar el resumen del negocio.');
    }

    return (await response.json()) as ResumenNegocio;
  }
}
