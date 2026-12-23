import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductoApi, ProductosService } from '../../core/productos.service';
import {
  MovimientoStockApi,
  ResumenStockApi,
  StockService,
  TipoMovimientoStock
} from '../../core/stock.service';

interface FormularioMovimiento {
  productoId: string;
  tipo: TipoMovimientoStock;
  cantidad: number | null;
  motivo: string;
}

@Component({
  selector: 'app-stock',
  imports: [DatePipe, DecimalPipe, FormsModule],
  templateUrl: './stock.component.html',
  styleUrl: './stock.component.scss'
})
export class StockComponent implements OnInit {
  private readonly stockService = inject(StockService);
  private readonly productosService = inject(ProductosService);

  readonly tamanoPagina = 25;

  productos: ProductoApi[] = [];
  movimientos: MovimientoStockApi[] = [];
  resumen: ResumenStockApi = {
    movimientosHoy: 0,
    entradasHoy: 0,
    salidasHoy: 0
  };

  busqueda = '';
  tipo: TipoMovimientoStock | 'Todos' = 'Todos';
  pagina = 1;
  total = 0;
  totalPaginas = 1;

  cargando = false;
  cargandoMovimientos = false;
  errorCarga = '';
  errorOperacion = '';

  modalAbierto = false;
  guardando = false;
  formulario: FormularioMovimiento = this.formularioVacio();

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;
  private busquedaTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  get productosActivos(): ProductoApi[] {
    return this.productos.filter((producto) => producto.activo);
  }

  get alertas(): ProductoApi[] {
    return this.productosActivos
      .filter((producto) => producto.stock <= producto.stockMinimo)
      .sort((a, b) => a.stock - b.stock || a.nombre.localeCompare(b.nombre));
  }

  get formularioValido(): boolean {
    const cantidad = this.formulario.cantidad;
    if (
      !this.formulario.productoId ||
      cantidad === null ||
      cantidad === undefined ||
      !Number.isFinite(Number(cantidad))
    ) {
      return false;
    }

    const valor = Number(cantidad);
    return this.formulario.tipo === 'Conteo' ? valor >= 0 : valor > 0;
  }

  get productoSeleccionado(): ProductoApi | undefined {
    return this.productosActivos.find(
      (producto) => producto.id === this.formulario.productoId
    );
  }

  get rangoVisible(): string {
    if (this.total === 0) {
      return 'Sin movimientos';
    }

    const desde = (this.pagina - 1) * this.tamanoPagina + 1;
    const hasta = Math.min(this.pagina * this.tamanoPagina, this.total);
    return `${desde}-${hasta} de ${this.total}`;
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.errorCarga = '';

    try {
      const [productos, resumen, pagina] = await Promise.all([
        this.productosService.listar(),
        this.stockService.obtenerResumen(),
        this.stockService.listarMovimientos(this.consultaMovimientos())
      ]);

      this.productos = productos;
      this.resumen = resumen;
      this.aplicarPagina(pagina);
      this.sincronizarFormulario();
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  async cargarMovimientos(): Promise<void> {
    this.cargandoMovimientos = true;
    this.errorCarga = '';

    try {
      const pagina = await this.stockService.listarMovimientos(this.consultaMovimientos());
      this.aplicarPagina(pagina);
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargandoMovimientos = false;
    }
  }

  onBusquedaCambiada(): void {
    if (this.busquedaTimer) {
      clearTimeout(this.busquedaTimer);
    }

    this.busquedaTimer = setTimeout(() => {
      this.pagina = 1;
      void this.cargarMovimientos();
    }, 300);
  }

  onTipoCambiado(): void {
    this.pagina = 1;
    void this.cargarMovimientos();
  }

  irAPagina(pagina: number): void {
    if (pagina < 1 || pagina > this.totalPaginas || pagina === this.pagina) {
      return;
    }

    this.pagina = pagina;
    void this.cargarMovimientos();
  }

  abrirNuevo(): void {
    this.errorOperacion = '';
    this.formulario = this.formularioVacio();
    const producto = this.productosActivos[0];
    if (producto) {
      this.formulario.productoId = producto.id;
    }
    this.modalAbierto = true;
  }

  reponer(producto: ProductoApi): void {
    // Se repone hasta el doble del stock mínimo para salir de la alerta.
    const objetivo = producto.stockMinimo * 2;
    const faltante = Math.max(objetivo - producto.stock, 1);
    this.errorOperacion = '';
    this.formulario = {
      productoId: producto.id,
      tipo: 'Entrada',
      cantidad: Math.round(faltante * 100) / 100,
      motivo: 'Reposición de stock'
    };
    this.modalAbierto = true;
  }

  cerrarModal(): void {
    if (this.guardando) {
      return;
    }
    this.modalAbierto = false;
    this.errorOperacion = '';
  }

  async guardar(): Promise<void> {
    if (!this.formularioValido || this.guardando) {
      return;
    }

    this.guardando = true;
    this.errorOperacion = '';

    try {
      const movimiento = await this.stockService.registrarAjuste({
        productoId: this.formulario.productoId,
        tipo: this.formulario.tipo,
        cantidad: Number(this.formulario.cantidad),
        motivo: this.formulario.motivo.trim() || null
      });

      this.modalAbierto = false;
      this.pagina = 1;
      await this.cargar();
      this.mostrarToast(
        `${this.etiquetaTipo(movimiento.tipo)} de stock registrada para ${movimiento.producto}.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.guardando = false;
    }
  }

  porcentajeStock(producto: ProductoApi): number {
    if (producto.stockMinimo <= 0) {
      return 100;
    }
    return Math.min(100, Math.round((producto.stock / producto.stockMinimo) * 100));
  }

  etiquetaTipo(tipo: TipoMovimientoStock): string {
    switch (tipo) {
      case 'Entrada':
        return 'Entrada';
      case 'Salida':
        return 'Salida';
      case 'Merma':
        return 'Merma';
      case 'Conteo':
        return 'Conteo';
    }
  }

  private consultaMovimientos() {
    return {
      busqueda: this.busqueda,
      tipo: this.tipo,
      pagina: this.pagina,
      tamanoPagina: this.tamanoPagina
    };
  }

  private aplicarPagina(pagina: {
    items: MovimientoStockApi[];
    total: number;
    pagina: number;
    totalPaginas: number;
  }): void {
    this.movimientos = pagina.items;
    this.total = pagina.total;
    this.pagina = pagina.pagina;
    this.totalPaginas = Math.max(1, pagina.totalPaginas);
  }

  private sincronizarFormulario(): void {
    if (
      this.formulario.productoId &&
      !this.productosActivos.some((producto) => producto.id === this.formulario.productoId)
    ) {
      this.formulario.productoId = '';
    }

    if (!this.formulario.productoId) {
      this.formulario.productoId = this.productosActivos[0]?.id ?? '';
    }
  }

  private formularioVacio(): FormularioMovimiento {
    return {
      productoId: '',
      tipo: 'Entrada',
      cantidad: null,
      motivo: ''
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
    }, 2800);
  }
}
