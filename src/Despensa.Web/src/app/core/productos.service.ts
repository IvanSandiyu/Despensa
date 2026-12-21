import { Injectable } from '@angular/core';
import { API_URL } from './api';

export type TipoVenta = 'Unidad' | 'Peso';

export interface ProductoApi {
  id: string;
  nombre: string;
  codigoBarras: string | null;
  proveedorId: string | null;
  proveedor: string | null;
  precioCosto: number | null;
  codigoProveedor: string | null;
  unidadesPorCaja: number | null;
  gananciaPorcentaje: number | null;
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
  precioCosto: number | null;
  proveedorId: string | null;
  codigoProveedor: string | null;
  unidadesPorCaja: number | null;
  gananciaPorcentaje: number | null;
}

export interface CrearProductoPayload extends ProductoPayload {
  stockInicial: number;
}

export interface ProductoExcelError {
  hoja: string;
  fila: number;
  mensaje: string;
}

export interface ImportarProductosExcelResultado {
  filasValidas: number;
  productosCreados: number;
  productosActualizados: number;
  productosVinculados: number;
  proveedoresCreados: number;
  filasOmitidasSinPrecio: number;
  filasDuplicadas: number;
  filasConError: number;
  hojasOmitidas: number;
  hojasSinImportar: string[];
  errores: ProductoExcelError[];
}

export interface ArchivoExcelDescargado {
  contenido: Blob;
  nombreArchivo: string;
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

  async importarExcel(archivo: File): Promise<ImportarProductosExcelResultado> {
    const datos = new FormData();
    datos.append('archivo', archivo, archivo.name);

    const response = await fetch(`${this.baseUrl}/importar-excel`, {
      method: 'POST',
      credentials: 'include',
      body: datos
    });

    if (!response.ok) {
      await this.lanzarErrorRespuesta(response);
    }

    return (await response.json()) as ImportarProductosExcelResultado;
  }

  async exportarExcel(): Promise<ArchivoExcelDescargado> {
    const response = await fetch(`${this.baseUrl}/exportar-excel`, {
      method: 'GET',
      credentials: 'include'
    });

    if (!response.ok) {
      await this.lanzarErrorRespuesta(response);
    }

    const contenido = await response.blob();
    const nombreArchivo = this.nombreArchivoRespuesta(response) ?? 'productos.xlsx';

    return { contenido, nombreArchivo };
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
      await this.lanzarErrorRespuesta(response);
    }

    return (await response.json()) as T;
  }

  private async lanzarErrorRespuesta(response: Response): Promise<never> {
    if (response.status === 401) {
      throw new Error('Tu sesión expiró. Volvé a iniciar sesión.');
    }

    const error = await response.json().catch(() => null);
    throw new Error(error?.message ?? 'No se pudo completar la operación.');
  }

  private nombreArchivoRespuesta(response: Response): string | null {
    const disposicion = response.headers.get('Content-Disposition');
    if (!disposicion) {
      return null;
    }

    const coincidencia = /filename\*?=(?:UTF-8''|")?([^";]+)/i.exec(disposicion);
    if (!coincidencia) {
      return null;
    }

    try {
      return decodeURIComponent(coincidencia[1].replace(/"/g, '').trim());
    } catch {
      return coincidencia[1].replace(/"/g, '').trim();
    }
  }
}
