import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { descargarCsv, sufijoFechaLocal } from '../../core/csv';
import {
  CATEGORIAS_PRODUCTO,
  CrearProductoPayload,
  ProductoApi,
  ProductoPayload,
  ProductosService,
  TipoVenta
} from '../../core/productos.service';

interface FormularioProducto {
  nombre: string;
  codigoBarras: string;
  categoria: string;
  precio: number | null;
  stock: number | null;
  stockMinimo: number | null;
  tipoVenta: TipoVenta;
}

@Component({
  selector: 'app-productos',
  imports: [CurrencyPipe, DecimalPipe, FormsModule],
  templateUrl: './productos.component.html',
  styleUrl: './productos.component.scss'
})
export class ProductosComponent implements OnInit {
  private readonly productosService = inject(ProductosService);

  readonly categorias = CATEGORIAS_PRODUCTO;

  productos: ProductoApi[] = [];

  busqueda = '';
  categoria = 'Todas';
  soloBajoStock = false;

  cargando = false;
  errorCarga = '';

  modalAbierto = false;
  editandoId: string | null = null;
  formulario: FormularioProducto = this.formularioVacio();
  guardando = false;
  errorFormulario = '';
  procesandoId: string | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  get filtrados(): ProductoApi[] {
    const termino = this.busqueda.trim().toLowerCase();

    return this.productos.filter((producto) => {
      const coincideTexto =
        termino.length === 0 ||
        producto.nombre.toLowerCase().includes(termino) ||
        (producto.codigoBarras ?? '').toLowerCase().includes(termino);
      const coincideCategoria = this.categoria === 'Todas' || producto.categoria === this.categoria;
      const coincideStock = !this.soloBajoStock || producto.stock <= producto.stockMinimo;

      return coincideTexto && coincideCategoria && coincideStock;
    });
  }

  get activos(): number {
    return this.productos.filter((producto) => producto.activo).length;
  }

  get conStockBajo(): number {
    return this.productos.filter((producto) => producto.stock <= producto.stockMinimo).length;
  }

  get valorInventario(): number {
    return this.productos.reduce(
      (total, producto) => total + producto.precio * producto.stock,
      0
    );
  }

  get formularioValido(): boolean {
    return (
      this.formulario.nombre.trim().length > 1 &&
      (this.formulario.precio ?? 0) > 0 &&
      (this.formulario.stock ?? 0) >= 0 &&
      (this.formulario.stockMinimo ?? 0) >= 0
    );
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.errorCarga = '';

    try {
      this.productos = await this.productosService.listar();
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  exportarCsv(): void {
    const productos = this.filtrados;
    if (productos.length === 0) {
      this.mostrarToast('No hay productos para exportar con los filtros actuales.');
      return;
    }

    descargarCsv(
      `productos-${sufijoFechaLocal()}.csv`,
      [
        'Nombre',
        'Código de barras',
        'Categoría',
        'Tipo de venta',
        'Precio',
        'Stock',
        'Stock mínimo',
        'Stock bajo',
        'Estado'
      ],
      productos.map((producto) => [
        producto.nombre,
        producto.codigoBarras ?? '',
        producto.categoria,
        producto.tipoVenta,
        producto.precio.toFixed(2),
        producto.stock,
        producto.stockMinimo,
        producto.stock <= producto.stockMinimo ? 'Sí' : 'No',
        producto.activo ? 'Activo' : 'Inactivo'
      ])
    );

    this.mostrarToast(`Exportados ${productos.length} productos a CSV.`);
  }

  abrirNuevo(): void {
    this.editandoId = null;
    this.formulario = this.formularioVacio();
    this.errorFormulario = '';
    this.modalAbierto = true;
  }

  editar(producto: ProductoApi): void {
    this.editandoId = producto.id;
    this.formulario = {
      nombre: producto.nombre,
      codigoBarras: producto.codigoBarras ?? '',
      categoria: producto.categoria,
      precio: producto.precio,
      stock: producto.stock,
      stockMinimo: producto.stockMinimo,
      tipoVenta: producto.tipoVenta
    };
    this.errorFormulario = '';
    this.modalAbierto = true;
  }

  cerrarModal(): void {
    if (this.guardando) {
      return;
    }
    this.modalAbierto = false;
    this.errorFormulario = '';
  }

  async guardar(): Promise<void> {
    if (!this.formularioValido || this.guardando) {
      return;
    }

    this.guardando = true;
    this.errorFormulario = '';

    const payload: ProductoPayload = {
      nombre: this.formulario.nombre.trim(),
      codigoBarras: this.formulario.codigoBarras.trim() || null,
      categoria: this.formulario.categoria,
      precio: Number(this.formulario.precio),
      tipoVenta: this.formulario.tipoVenta,
      stockMinimo: Number(this.formulario.stockMinimo ?? 0)
    };

    try {
      if (this.editandoId === null) {
        const nuevo: CrearProductoPayload = {
          ...payload,
          stockInicial: Number(this.formulario.stock ?? 0)
        };
        await this.productosService.crear(nuevo);
        this.mostrarToast('Producto agregado.');
      } else {
        await this.productosService.actualizar(this.editandoId, payload);
        this.mostrarToast('Producto actualizado.');
      }

      this.modalAbierto = false;
      await this.cargar();
    } catch (error) {
      this.errorFormulario = this.mensajeError(error);
    } finally {
      this.guardando = false;
    }
  }

  async alternarActivo(producto: ProductoApi): Promise<void> {
    if (this.procesandoId !== null) {
      return;
    }

    this.procesandoId = producto.id;
    this.errorCarga = '';

    try {
      const actualizado = await this.productosService.cambiarEstado(producto.id, !producto.activo);
      this.productos = this.productos.map((item) =>
        item.id === actualizado.id ? actualizado : item
      );
      this.mostrarToast(actualizado.activo ? 'Producto activado.' : 'Producto desactivado.');
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.procesandoId = null;
    }
  }

  private formularioVacio(): FormularioProducto {
    return {
      nombre: '',
      codigoBarras: '',
      categoria: 'Almacén',
      precio: null,
      stock: 0,
      stockMinimo: 3,
      tipoVenta: 'Unidad'
    };
  }

  private mensajeError(error: unknown): string {
    return error instanceof Error ? error.message : 'Ocurrió un error inesperado.';
  }

  private mostrarToast(mensaje: string): void {
    this.toast = mensaje;
    if (this.toastTimer) {
      clearTimeout(this.toastTimer);
    }
    this.toastTimer = setTimeout(() => {
      this.toast = '';
    }, 2600);
  }
}
