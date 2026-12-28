import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { descargarCsv, sufijoFechaLocal } from '../../core/csv';
import { ClienteFiadoApi, FiadoService } from '../../core/fiado.service';
import { ProductoApi, ProductosService } from '../../core/productos.service';
import {
  CrearVentaPayload,
  MEDIOS_PAGO,
  MedioPago,
  VentaApi,
  VentasService
} from '../../core/ventas.service';

interface LineaCarrito {
  producto: ProductoApi;
  cantidad: number;
}

type PeriodoExportacionVentas = 'dia' | 'mes' | 'anio';

@Component({
  selector: 'app-ventas',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule, RouterLink],
  templateUrl: './ventas.component.html',
  styleUrl: './ventas.component.scss'
})
export class VentasComponent implements OnInit {
  private readonly productosService = inject(ProductosService);
  private readonly ventasService = inject(VentasService);
  private readonly fiadoService = inject(FiadoService);

  readonly mediosPago = MEDIOS_PAGO;
  readonly presetsGramos = [100, 200, 250, 500];

  productos: ProductoApi[] = [];
  ventas: VentaApi[] = [];
  clientesFiado: ClienteFiadoApi[] = [];

  busqueda = '';
  carrito: LineaCarrito[] = [];
  medioPago: MedioPago = 'Efectivo';
  clienteFiadoId: string | null = null;

  modalPesoAbierto = false;
  productoPeso: ProductoApi | null = null;
  gramosPeso: number | null = null;

  cargando = false;
  errorCarga = '';
  errorOperacion = '';
  cobrando = false;
  anulandoId: string | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  get productosActivos(): ProductoApi[] {
    return this.productos.filter((producto) => producto.activo);
  }

  get clientesFiadoActivos(): ClienteFiadoApi[] {
    return this.clientesFiado.filter((cliente) => cliente.activo);
  }

  get productosFiltrados(): ProductoApi[] {
    const termino = this.busqueda.trim().toLowerCase();
    const activos = this.productosActivos;

    if (termino.length === 0) {
      return activos;
    }

    return activos.filter(
      (producto) =>
        producto.nombre.toLowerCase().includes(termino) ||
        (producto.codigoBarras ?? '').toLowerCase().includes(termino)
    );
  }

  get cantidadItems(): number {
    return this.carrito.reduce((total, linea) => total + linea.cantidad, 0);
  }

  get total(): number {
    return this.carrito.reduce((total, linea) => total + this.subtotalLinea(linea), 0);
  }

  get gramosPesoNumero(): number {
    const valor = Number(this.gramosPeso);
    return Number.isFinite(valor) ? valor : 0;
  }

  get maxGramosPeso(): number {
    return this.productoPeso ? this.gramosDisponibles(this.productoPeso) : 0;
  }

  get subtotalPesoModal(): number {
    if (!this.productoPeso) {
      return 0;
    }
    return this.calcularSubtotal(this.productoPeso.precio, this.gramosPesoNumero / 1000);
  }

  get pesoModalValido(): boolean {
    const gramos = this.gramosPesoNumero;
    return (
      this.productoPeso !== null &&
      Number.isInteger(gramos) &&
      gramos >= 1 &&
      gramos <= this.maxGramosPeso
    );
  }

  get productoPesoEnCarrito(): boolean {
    return (
      this.productoPeso !== null &&
      this.carrito.some((linea) => linea.producto.id === this.productoPeso!.id)
    );
  }

  get ventasHoy(): VentaApi[] {
    return this.ventas.filter(
      (venta) => venta.estado === 'Cobrada' && this.esHoy(venta.fechaUtc)
    );
  }

  get totalCobradoHoy(): number {
    return this.ventasHoy.reduce((total, venta) => total + venta.total, 0);
  }

  get ticketPromedioHoy(): number {
    return this.ventasHoy.length === 0 ? 0 : this.totalCobradoHoy / this.ventasHoy.length;
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.errorCarga = '';

    try {
      const [productos, ventas, clientesFiado] = await Promise.all([
        this.productosService.listar(),
        this.ventasService.listar(),
        this.fiadoService.listarClientes()
      ]);
      this.productos = productos;
      this.ventas = ventas;
      this.clientesFiado = clientesFiado;
      this.sincronizarClienteFiado();
      this.sincronizarCarrito();
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  seleccionarProducto(producto: ProductoApi): void {
    if (producto.stock <= 0 || this.cobrando) {
      return;
    }

    if (producto.tipoVenta === 'Peso') {
      this.abrirModalPeso(producto);
      return;
    }

    this.agregar(producto);
  }

  abrirModalPeso(producto: ProductoApi): void {
    if (producto.stock <= 0 || this.cobrando) {
      return;
    }

    const existente = this.carrito.find((linea) => linea.producto.id === producto.id);
    const maximo = this.gramosDisponibles(producto);
    const inicial = existente
      ? Math.min(this.gramosLinea(existente), maximo)
      : Math.min(100, maximo);

    this.productoPeso = producto;
    this.gramosPeso = inicial > 0 ? inicial : null;
    this.modalPesoAbierto = true;
  }

  cerrarModalPeso(): void {
    if (this.cobrando) {
      return;
    }
    this.modalPesoAbierto = false;
    this.productoPeso = null;
    this.gramosPeso = null;
  }

  elegirPresetGramos(gramos: number): void {
    if (!this.productoPeso || gramos > this.maxGramosPeso) {
      return;
    }
    this.gramosPeso = gramos;
  }

  confirmarVentaPorPeso(): void {
    if (!this.pesoModalValido || !this.productoPeso || this.cobrando) {
      return;
    }

    const producto = this.productoPeso;
    const gramos = this.gramosPesoNumero;
    const cantidad = this.redondear(gramos / 1000, 3);
    const existente = this.carrito.some((linea) => linea.producto.id === producto.id);

    this.carrito = existente
      ? this.carrito.map((linea) =>
          linea.producto.id === producto.id ? { producto, cantidad } : linea
        )
      : [...this.carrito, { producto, cantidad }];

    this.cerrarModalPeso();
    this.mostrarToast(`${producto.nombre}: ${gramos} g en el ticket.`);
  }

  agregar(producto: ProductoApi): void {
    if (producto.stock <= 0 || this.cobrando) {
      return;
    }

    const existente = this.carrito.find((linea) => linea.producto.id === producto.id);

    if (existente) {
      const nuevaCantidad = Math.min(
        producto.stock,
        this.redondear(existente.cantidad + 1, 3)
      );
      if (nuevaCantidad === existente.cantidad) {
        this.mostrarToast(`No queda más stock de ${producto.nombre}.`);
        return;
      }
      this.carrito = this.carrito.map((linea) =>
        linea.producto.id === producto.id
          ? { producto, cantidad: nuevaCantidad }
          : linea
      );
      return;
    }

    this.carrito = [
      ...this.carrito,
      { producto, cantidad: Math.min(1, producto.stock) }
    ];
  }

  gramosLinea(linea: LineaCarrito): number {
    return Math.round(linea.cantidad * 1000);
  }

  gramosDisponibles(producto: ProductoApi): number {
    return Math.max(0, this.redondear(producto.stock * 1000, 0));
  }

  subtotalLinea(linea: LineaCarrito): number {
    return this.calcularSubtotal(linea.producto.precio, linea.cantidad);
  }

  fijarGramos(linea: LineaCarrito, valor: number): void {
    const gramos = Number(valor);
    if (!Number.isFinite(gramos) || !Number.isInteger(gramos) || gramos <= 0) {
      return;
    }

    const limitado = Math.min(gramos, this.gramosDisponibles(linea.producto));
    if (limitado <= 0) {
      return;
    }

    this.fijarCantidad(linea, limitado / 1000);
  }

  cambiarGramos(linea: LineaCarrito, direccion: 1 | -1): void {
    if (this.cobrando) {
      return;
    }

    const actuales = this.gramosLinea(linea);
    const nuevos = actuales + 50 * direccion;

    if (nuevos <= 0) {
      this.quitar(linea);
      return;
    }

    const limitado = Math.min(nuevos, this.gramosDisponibles(linea.producto));
    if (limitado === actuales) {
      if (direccion > 0) {
        this.mostrarToast(`No queda más stock de ${linea.producto.nombre}.`);
      }
      return;
    }

    this.fijarCantidad(linea, limitado / 1000);
  }

  calcularSubtotal(precio: number, cantidad: number): number {
    return this.redondear(precio * cantidad, 2);
  }

  cambiarCantidad(linea: LineaCarrito, direccion: 1 | -1): void {
    if (this.cobrando) {
      return;
    }

    const paso = linea.producto.tipoVenta === 'Peso' ? 0.1 : 1;
    const minimo = linea.producto.tipoVenta === 'Peso' ? 0.1 : 1;
    const nuevaCantidad = this.redondear(linea.cantidad + paso * direccion, 3);

    if (nuevaCantidad < minimo) {
      this.quitar(linea);
      return;
    }

    this.fijarCantidad(linea, Math.min(nuevaCantidad, linea.producto.stock));
  }

  fijarCantidad(linea: LineaCarrito, valor: number): void {
    const cantidad = Number(valor);
    if (!Number.isFinite(cantidad) || cantidad <= 0) {
      return;
    }

    const redondeada =
      linea.producto.tipoVenta === 'Peso'
        ? this.redondear(cantidad, 3)
        : Math.round(cantidad);
    const minimo = linea.producto.tipoVenta === 'Peso' ? 0.001 : 1;

    if (redondeada < minimo) {
      return;
    }

    const limitada = Math.min(redondeada, linea.producto.stock);
    this.carrito = this.carrito.map((item) =>
      item.producto.id === linea.producto.id ? { ...item, cantidad: limitada } : item
    );
  }

  quitar(linea: LineaCarrito): void {
    if (this.cobrando) {
      return;
    }
    this.carrito = this.carrito.filter((item) => item.producto.id !== linea.producto.id);
  }

  vaciar(): void {
    if (this.cobrando) {
      return;
    }
    this.carrito = [];
    this.clienteFiadoId = null;
  }

  elegirMedio(medio: MedioPago): void {
    if (this.cobrando) {
      return;
    }
    this.medioPago = medio;
    if (medio !== 'Fiado') {
      this.clienteFiadoId = null;
    }
  }

  async cobrar(): Promise<void> {
    if (this.carrito.length === 0 || this.cobrando || this.cargando) {
      return;
    }

    if (this.medioPago === 'Fiado' && this.clienteFiadoId === null) {
      this.mostrarToast('Elegí el cliente registrado para registrar la venta fiada.');
      return;
    }

    this.cobrando = true;
    this.errorOperacion = '';

    const payload: CrearVentaPayload = {
      cliente: null,
      clienteFiadoId: this.medioPago === 'Fiado' ? this.clienteFiadoId : null,
      medioPago: this.medioPago,
      lineas: this.carrito.map((linea) => ({
        productoId: linea.producto.id,
        cantidad:
          linea.producto.tipoVenta === 'Peso'
            ? this.redondear(linea.cantidad, 3)
            : Math.round(linea.cantidad)
      }))
    };

    try {
      const venta = await this.ventasService.crear(payload);
      this.ventas = [venta, ...this.ventas];
      this.descontarStockLocal(venta);
      const eraFiada = this.medioPago === 'Fiado';
      this.carrito = [];
      this.clienteFiadoId = null;
      if (eraFiada) {
        await this.recargarClientesFiado();
      }
      this.mostrarToast(
        `Venta ${venta.numeroComprobante} cobrada por ${this.formatearMoneda(venta.total)}.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
      // El stock o el precio pueden haber cambiado desde otra sesión: refrescamos para
      // que el ticket muestre los datos vigentes.
      await this.cargar();
    } finally {
      this.cobrando = false;
    }
  }

  async anular(venta: VentaApi): Promise<void> {
    if (venta.estado === 'Anulada' || this.anulandoId !== null) {
      return;
    }

    this.anulandoId = venta.id;
    this.errorOperacion = '';

    try {
      const anulada = await this.ventasService.anular(venta.id);
      this.ventas = this.ventas.map((item) => (item.id === anulada.id ? anulada : item));
      this.reponerStockLocal(anulada);
      if (anulada.medioPago === 'Fiado') {
        await this.recargarClientesFiado();
      }
      this.mostrarToast(
        `Venta ${anulada.numeroComprobante} anulada. No se eliminó del historial.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.anulandoId = null;
    }
  }

  exportarVentas(periodo: PeriodoExportacionVentas): void {
    const ahora = new Date();
    const ventasPeriodo = this.ventas.filter((venta) => {
      const fecha = new Date(venta.fechaUtc);

      if (periodo === 'dia') {
        return this.mismaFecha(fecha, ahora);
      }

      if (periodo === 'mes') {
        return (
          fecha.getFullYear() === ahora.getFullYear() &&
          fecha.getMonth() === ahora.getMonth()
        );
      }

      return fecha.getFullYear() === ahora.getFullYear();
    });

    if (ventasPeriodo.length === 0) {
      const periodoTexto =
        periodo === 'dia' ? 'hoy' : periodo === 'mes' ? 'este mes' : 'este año';
      this.mostrarToast(`No hay ventas para exportar de ${periodoTexto}.`);
      return;
    }

    const sufijo =
      periodo === 'dia'
        ? sufijoFechaLocal(ahora)
        : periodo === 'mes'
          ? `${ahora.getFullYear()}-${String(ahora.getMonth() + 1).padStart(2, '0')}`
          : String(ahora.getFullYear());

    descargarCsv(
      `ventas-${periodo}-${sufijo}.csv`,
      [
        'Comprobante',
        'Fecha',
        'Cliente',
        'Medio de pago',
        'Estado',
        'Fecha de anulación',
        'Cantidad de ítems',
        'Total',
        'Detalle'
      ],
      ventasPeriodo.map((venta) => [
        venta.numeroComprobante,
        this.formatearFechaLocal(venta.fechaUtc),
        venta.cliente,
        venta.medioPago,
        venta.estado,
        venta.fechaAnulacionUtc ? this.formatearFechaLocal(venta.fechaAnulacionUtc) : '',
        venta.cantidadItems,
        venta.total.toFixed(2),
        venta.lineas
          .map((linea) =>
            linea.tipoVenta === 'Peso'
              ? `${this.redondear(linea.cantidad * 1000, 0)} g ${linea.nombreProducto}`
              : `${linea.cantidad} u. ${linea.nombreProducto}`
          )
          .join(' | ')
      ])
    );

    const periodoTexto =
      periodo === 'dia' ? 'de hoy' : periodo === 'mes' ? 'del mes' : 'del año';
    this.mostrarToast(`Exportadas ${ventasPeriodo.length} ventas ${periodoTexto}.`);
  }

  private descontarStockLocal(venta: VentaApi): void {
    this.productos = this.productos.map((producto) => {
      const linea = venta.lineas.find((item) => item.productoId === producto.id);
      if (!linea) {
        return producto;
      }

      return {
        ...producto,
        stock: Math.max(0, this.redondear(producto.stock - linea.cantidad, 3))
      };
    });
  }

  private reponerStockLocal(venta: VentaApi): void {
    this.productos = this.productos.map((producto) => {
      const linea = venta.lineas.find((item) => item.productoId === producto.id);
      if (!linea) {
        return producto;
      }

      return {
        ...producto,
        stock: this.redondear(producto.stock + linea.cantidad, 3)
      };
    });
  }

  private async recargarClientesFiado(): Promise<void> {
    try {
      this.clientesFiado = await this.fiadoService.listarClientes();
      this.sincronizarClienteFiado();
    } catch {
      // La venta ya quedó registrada; si falla la recarga se actualizará al recargar la vista.
    }
  }

  private sincronizarClienteFiado(): void {
    if (
      this.clienteFiadoId !== null &&
      !this.clientesFiadoActivos.some((cliente) => cliente.id === this.clienteFiadoId)
    ) {
      this.clienteFiadoId = null;
    }
  }

  private sincronizarCarrito(): void {
    if (this.carrito.length === 0) {
      return;
    }

    const productosPorId = new Map(this.productos.map((producto) => [producto.id, producto]));
    const items: LineaCarrito[] = [];

    for (const linea of this.carrito) {
      const producto = productosPorId.get(linea.producto.id);
      if (!producto || !producto.activo || producto.stock <= 0) {
        continue;
      }

      const cantidad =
        producto.tipoVenta === 'Peso'
          ? this.redondear(Math.min(linea.cantidad, producto.stock), 3)
          : Math.min(linea.cantidad, producto.stock);
      if (cantidad > 0) {
        items.push({ producto, cantidad });
      }
    }

    this.carrito = items;
  }

  private esHoy(fechaUtc: string): boolean {
    return this.mismaFecha(new Date(fechaUtc), new Date());
  }

  private mismaFecha(fecha: Date, otraFecha: Date): boolean {
    return (
      fecha.getFullYear() === otraFecha.getFullYear() &&
      fecha.getMonth() === otraFecha.getMonth() &&
      fecha.getDate() === otraFecha.getDate()
    );
  }

  private formatearFechaLocal(fechaUtc: string): string {
    const fecha = new Date(fechaUtc);
    const dia = String(fecha.getDate()).padStart(2, '0');
    const mes = String(fecha.getMonth() + 1).padStart(2, '0');
    const anio = fecha.getFullYear();
    const horas = String(fecha.getHours()).padStart(2, '0');
    const minutos = String(fecha.getMinutes()).padStart(2, '0');

    return `${dia}/${mes}/${anio} ${horas}:${minutos}`;
  }

  private redondear(valor: number, decimales: number): number {
    const factor = 10 ** decimales;
    return Math.round((valor + Number.EPSILON) * factor) / factor;
  }

  private formatearMoneda(valor: number): string {
    return new Intl.NumberFormat('es-AR', {
      style: 'currency',
      currency: 'ARS',
      maximumFractionDigits: 2
    }).format(valor);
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
