import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { descargarCsv, sufijoFechaLocal } from '../../core/csv';
import {
  CATEGORIAS_PRODUCTO,
  CrearProductoPayload,
  ImportarProductosExcelResultado,
  ProductoApi,
  ProductoPayload,
  ProductosService,
  TipoVenta
} from '../../core/productos.service';
import { ProveedorApi, ProveedoresService } from '../../core/proveedores.service';

interface FormularioProducto {
  nombre: string;
  codigoBarras: string;
  categoria: string;
  precio: number | null;
  stock: number | null;
  stockMinimo: number | null;
  tipoVenta: TipoVenta;
  proveedorId: string;
  precioCosto: number | null;
  codigoProveedor: string;
  unidadesPorCaja: number | null;
  gananciaPorcentaje: number | null;
}

type OrdenColumna = 'ninguno' | 'asc' | 'desc';

@Component({
  selector: 'app-productos',
  imports: [CurrencyPipe, DecimalPipe, FormsModule],
  templateUrl: './productos.component.html',
  styleUrl: './productos.component.scss'
})
export class ProductosComponent implements OnInit {
  private readonly productosService = inject(ProductosService);
  private readonly proveedoresService = inject(ProveedoresService);
  private readonly maximoBytesExcel = 10 * 1024 * 1024;

  readonly categorias = CATEGORIAS_PRODUCTO;

  productos: ProductoApi[] = [];
  proveedores: ProveedorApi[] = [];

  busqueda = '';
  categoria = 'Todas';
  soloBajoStock = false;
  ordenPrecio: OrdenColumna = 'ninguno';
  ordenStock: OrdenColumna = 'ninguno';

  cargando = false;
  errorCarga = '';

  importandoExcel = false;
  exportandoExcel = false;
  errorExcel = '';
  resultadoImportacion: ImportarProductosExcelResultado | null = null;

  modalAbierto = false;
  editandoId: string | null = null;
  formulario: FormularioProducto = this.formularioVacio();
  guardando = false;
  errorFormulario = '';
  procesandoId: string | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await Promise.all([this.cargar(), this.cargarProveedores()]);
  }

  get filtrados(): ProductoApi[] {
    const termino = this.busqueda.trim().toLowerCase();

    const filtrados = this.productos.filter((producto) => {
      const coincideTexto =
        termino.length === 0 ||
        producto.nombre.toLowerCase().includes(termino) ||
        (producto.codigoBarras ?? '').toLowerCase().includes(termino) ||
        (producto.proveedor ?? '').toLowerCase().includes(termino) ||
        (producto.codigoProveedor ?? '').toLowerCase().includes(termino);
      const coincideCategoria = this.categoria === 'Todas' || producto.categoria === this.categoria;
      const coincideStock = !this.soloBajoStock || producto.stock <= producto.stockMinimo;

      return coincideTexto && coincideCategoria && coincideStock;
    });

    if (this.ordenPrecio === 'asc') {
      return [...filtrados].sort((a, b) => a.precio - b.precio);
    }

    if (this.ordenPrecio === 'desc') {
      return [...filtrados].sort((a, b) => b.precio - a.precio);
    }

    if (this.ordenStock === 'asc') {
      return [...filtrados].sort((a, b) => a.stock - b.stock);
    }

    if (this.ordenStock === 'desc') {
      return [...filtrados].sort((a, b) => b.stock - a.stock);
    }

    return filtrados;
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
    const costo = this.formulario.precioCosto;
    const costoValido =
      costo === null ||
      costo === undefined ||
      (!Number.isNaN(Number(costo)) && Number(costo) >= 0);

    const unidades = this.formulario.unidadesPorCaja;
    const unidadesValidas =
      unidades === null ||
      unidades === undefined ||
      (Number.isInteger(Number(unidades)) && Number(unidades) > 0);

    const ganancia = this.formulario.gananciaPorcentaje;
    const gananciaValida =
      ganancia === null || ganancia === undefined || Number(ganancia) >= 0;

    return (
      this.formulario.nombre.trim().length > 1 &&
      (this.formulario.precio ?? 0) > 0 &&
      (this.formulario.stock ?? 0) >= 0 &&
      (this.formulario.stockMinimo ?? 0) >= 0 &&
      costoValido &&
      unidadesValidas &&
      gananciaValida
    );
  }

  get erroresImportacionVisibles(): ImportarProductosExcelResultado['errores'] {
    return this.resultadoImportacion?.errores.slice(0, 25) ?? [];
  }

  alternarOrdenPrecio(): void {
    this.ordenStock = 'ninguno';
    this.ordenPrecio = this.siguienteOrden(this.ordenPrecio);
  }

  indicadorOrdenPrecio(): string {
    return this.indicadorOrden(this.ordenPrecio);
  }

  alternarOrdenStock(): void {
    this.ordenPrecio = 'ninguno';
    this.ordenStock = this.siguienteOrden(this.ordenStock);
  }

  indicadorOrdenStock(): string {
    return this.indicadorOrden(this.ordenStock);
  }

  private siguienteOrden(actual: OrdenColumna): OrdenColumna {
    if (actual === 'ninguno') {
      return 'asc';
    }

    if (actual === 'asc') {
      return 'desc';
    }

    return 'ninguno';
  }

  private indicadorOrden(orden: OrdenColumna): string {
    if (orden === 'asc') {
      return ' ↑';
    }

    if (orden === 'desc') {
      return ' ↓';
    }

    return '';
  }

  alCambiarVenderPorUnidad(venderPorUnidad: boolean): void {
    const nuevoTipo: TipoVenta = venderPorUnidad ? 'Unidad' : 'Peso';
    if (this.formulario.tipoVenta === nuevoTipo) {
      return;
    }

    this.formulario.tipoVenta = nuevoTipo;
    // Las cajas se expresan en unidades o en gramos según la forma de venta.
    this.formulario.unidadesPorCaja = null;
  }

  alCambiarPrecioCosto(): void {
    this.recalcularPrecioPorGanancia();
  }

  alCambiarGanancia(): void {
    this.recalcularPrecioPorGanancia();
  }

  alCambiarPrecioVenta(): void {
    this.recalcularGananciaPorPrecio();
  }

  private recalcularPrecioPorGanancia(): void {
    const costo = this.numeroONulo(this.formulario.precioCosto);
    const ganancia = this.numeroONulo(this.formulario.gananciaPorcentaje);

    if (costo === null || ganancia === null || costo < 0) {
      return;
    }

    this.formulario.precio = this.redondearMoneda(costo * (1 + ganancia / 100));
  }

  private recalcularGananciaPorPrecio(): void {
    const costo = this.numeroONulo(this.formulario.precioCosto);
    const precio = this.numeroONulo(this.formulario.precio);

    if (costo === null || precio === null || costo <= 0) {
      return;
    }

    this.formulario.gananciaPorcentaje = this.redondearPorcentaje(((precio - costo) / costo) * 100);
  }

  private numeroONulo(valor: number | null | undefined): number | null {
    if (valor === null || valor === undefined || valor === ('' as unknown)) {
      return null;
    }

    const numero = Number(valor);
    return Number.isNaN(numero) ? null : numero;
  }

  private redondearMoneda(valor: number): number {
    return Math.round((valor + Number.EPSILON) * 100) / 100;
  }

  private redondearPorcentaje(valor: number): number {
    return Math.round((valor + Number.EPSILON) * 100) / 100;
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

  async cargarProveedores(): Promise<void> {
    try {
      this.proveedores = await this.proveedoresService.listar();
    } catch {
      this.proveedores = [];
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

  async importarExcel(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';

    if (!archivo || this.importandoExcel) {
      return;
    }

    this.errorExcel = '';
    this.resultadoImportacion = null;

    if (!archivo.name.toLowerCase().endsWith('.xlsx')) {
      this.errorExcel = 'El archivo debe tener extensión .xlsx.';
      return;
    }

    if (archivo.size > this.maximoBytesExcel) {
      this.errorExcel = 'El archivo supera el tamaño máximo permitido (10 MB).';
      return;
    }

    this.importandoExcel = true;

    try {
      const resultado = await this.productosService.importarExcel(archivo);
      this.resultadoImportacion = resultado;
      this.mostrarToast(
        `Excel procesado: ${resultado.productosCreados} creados y ${resultado.productosActualizados} actualizados.`
      );
      await Promise.all([this.cargar(), this.cargarProveedores()]);
    } catch (error) {
      this.errorExcel = this.mensajeError(error);
    } finally {
      this.importandoExcel = false;
    }
  }

  async exportarExcel(): Promise<void> {
    if (this.exportandoExcel) {
      return;
    }

    this.exportandoExcel = true;
    this.errorExcel = '';

    try {
      const archivo = await this.productosService.exportarExcel();
      this.descargarBlob(archivo.contenido, archivo.nombreArchivo);
      this.mostrarToast('Catálogo exportado a Excel.');
    } catch (error) {
      this.errorExcel = this.mensajeError(error);
    } finally {
      this.exportandoExcel = false;
    }
  }

  cerrarResultadoImportacion(): void {
    this.resultadoImportacion = null;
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
      tipoVenta: producto.tipoVenta,
      proveedorId: producto.proveedorId ?? '',
      precioCosto: producto.precioCosto,
      codigoProveedor: producto.codigoProveedor ?? '',
      unidadesPorCaja: producto.unidadesPorCaja,
      gananciaPorcentaje:
        producto.gananciaPorcentaje ??
        (producto.precioCosto !== null && producto.precioCosto > 0
          ? this.redondearPorcentaje(
              ((producto.precio - producto.precioCosto) / producto.precioCosto) * 100
            )
          : null)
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

    const precioCosto =
      this.formulario.precioCosto === null || this.formulario.precioCosto === undefined
        ? null
        : Number(this.formulario.precioCosto);

    const ganancia = this.numeroONulo(this.formulario.gananciaPorcentaje);

    const payload: ProductoPayload = {
      nombre: this.formulario.nombre.trim(),
      codigoBarras: this.formulario.codigoBarras.trim() || null,
      categoria: this.formulario.categoria,
      precio: Number(this.formulario.precio),
      tipoVenta: this.formulario.tipoVenta,
      stockMinimo: Number(this.formulario.stockMinimo ?? 0),
      precioCosto: Number.isNaN(precioCosto) ? null : precioCosto,
      proveedorId: this.formulario.proveedorId || null,
      codigoProveedor: this.formulario.codigoProveedor.trim() || null,
      unidadesPorCaja: this.numeroONulo(this.formulario.unidadesPorCaja),
      gananciaPorcentaje: ganancia === null ? null : this.redondearPorcentaje(ganancia)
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
      tipoVenta: 'Unidad',
      proveedorId: '',
      precioCosto: null,
      codigoProveedor: '',
      unidadesPorCaja: null,
      gananciaPorcentaje: null
    };
  }

  private mensajeError(error: unknown): string {
    return error instanceof Error ? error.message : 'Ocurrió un error inesperado.';
  }

  private descargarBlob(blob: Blob, nombreArchivo: string): void {
    const url = URL.createObjectURL(blob);
    const enlace = document.createElement('a');

    enlace.href = url;
    enlace.download = nombreArchivo;
    enlace.style.display = 'none';

    document.body.appendChild(enlace);
    enlace.click();
    document.body.removeChild(enlace);

    setTimeout(() => URL.revokeObjectURL(url), 0);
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
