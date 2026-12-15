import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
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

@Component({
  selector: 'app-ventas',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule],
  templateUrl: './ventas.component.html',
  styleUrl: './ventas.component.scss'
})
export class VentasComponent implements OnInit {
  private readonly productosService = inject(ProductosService);
  private readonly ventasService = inject(VentasService);

  readonly mediosPago = MEDIOS_PAGO;

  productos: ProductoApi[] = [];
  ventas: VentaApi[] = [];

  busqueda = '';
  carrito: LineaCarrito[] = [];
  medioPago: MedioPago = 'Efectivo';
  clienteFiado = '';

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
    return this.carrito.reduce(
      (total, linea) => total + linea.producto.precio * linea.cantidad,
      0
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
      const [productos, ventas] = await Promise.all([
        this.productosService.listar(),
        this.ventasService.listar()
      ]);
      this.productos = productos;
      this.ventas = ventas;
      this.sincronizarCarrito();
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  agregar(producto: ProductoApi): void {
    if (producto.stock <= 0 || this.cobrando) {
      return;
    }

    const paso = producto.tipoVenta === 'Peso' ? 0.5 : 1;
    const existente = this.carrito.find((linea) => linea.producto.id === producto.id);

    if (existente) {
      const nuevaCantidad = Math.min(
        producto.stock,
        this.redondear(existente.cantidad + paso, 3)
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
      { producto, cantidad: Math.min(paso, producto.stock) }
    ];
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
    this.clienteFiado = '';
  }

  elegirMedio(medio: MedioPago): void {
    if (this.cobrando) {
      return;
    }
    this.medioPago = medio;
    if (medio !== 'Fiado') {
      this.clienteFiado = '';
    }
  }

  async cobrar(): Promise<void> {
    if (this.carrito.length === 0 || this.cobrando || this.cargando) {
      return;
    }

    const cliente = this.clienteFiado.trim();
    if (this.medioPago === 'Fiado' && cliente.length === 0) {
      this.mostrarToast('Escribí el nombre del cliente para registrar la venta fiada.');
      return;
    }

    this.cobrando = true;
    this.errorOperacion = '';

    const payload: CrearVentaPayload = {
      cliente: this.medioPago === 'Fiado' ? cliente : null,
      medioPago: this.medioPago,
      lineas: this.carrito.map((linea) => ({
        productoId: linea.producto.id,
        cantidad: linea.cantidad
      }))
    };

    try {
      const venta = await this.ventasService.crear(payload);
      this.ventas = [venta, ...this.ventas];
      this.descontarStockLocal(venta);
      this.carrito = [];
      this.clienteFiado = '';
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
      this.mostrarToast(
        `Venta ${anulada.numeroComprobante} anulada. No se eliminó del historial.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.anulandoId = null;
    }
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

      const cantidad = Math.min(linea.cantidad, producto.stock);
      if (cantidad > 0) {
        items.push({ producto, cantidad });
      }
    }

    this.carrito = items;
  }

  private esHoy(fechaUtc: string): boolean {
    const fecha = new Date(fechaUtc);
    const hoy = new Date();

    return (
      fecha.getFullYear() === hoy.getFullYear() &&
      fecha.getMonth() === hoy.getMonth() &&
      fecha.getDate() === hoy.getDate()
    );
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
