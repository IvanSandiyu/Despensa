import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { descargarCsv, sufijoFechaLocal } from '../../core/csv';
import {
  CompraApi,
  ComprasService,
  CrearCompraLineaPayload
} from '../../core/compras.service';
import { ProductoApi, ProductosService } from '../../core/productos.service';
import { ProveedorApi, ProveedoresService } from '../../core/proveedores.service';

type Pestana = 'proveedores' | 'compras';

interface FormularioProveedor {
  nombre: string;
  rubro: string;
  contacto: string;
  telefono: string;
}

interface LineaCompraFormulario {
  productoId: string | null;
  cantidad: number | null;
  precioUnitario: number | null;
  esCaja: boolean;
  esGramo: boolean;
  unidadesPorCaja: number | null;
}

interface FormularioCompra {
  proveedorId: string | null;
  comprobante: string;
  recibirAhora: boolean;
  lineas: LineaCompraFormulario[];
}

@Component({
  selector: 'app-proveedores',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule],
  templateUrl: './proveedores.component.html',
  styleUrl: './proveedores.component.scss'
})
export class ProveedoresComponent implements OnInit {
  private readonly proveedoresService = inject(ProveedoresService);
  private readonly comprasService = inject(ComprasService);
  private readonly productosService = inject(ProductosService);

  proveedores: ProveedorApi[] = [];
  compras: CompraApi[] = [];
  productos: ProductoApi[] = [];
  pestana: Pestana = 'proveedores';

  cargando = false;
  errorCarga = '';
  errorOperacion = '';

  modalProveedor = false;
  editandoProveedorId: string | null = null;
  formularioProveedor: FormularioProveedor = this.proveedorVacio();
  guardandoProveedor = false;
  errorFormularioProveedor = '';
  procesandoProveedorId: string | null = null;

  modalCompra = false;
  formularioCompra: FormularioCompra = this.compraVacia();
  guardandoCompra = false;
  errorFormularioCompra = '';

  recibiendoId: string | null = null;
  compraDetalleId: string | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  get proveedoresActivos(): number {
    return this.proveedores.filter((proveedor) => proveedor.activo).length;
  }

  get proveedoresDisponibles(): ProveedorApi[] {
    return this.proveedores.filter((proveedor) => proveedor.activo);
  }

  get productosActivos(): ProductoApi[] {
    return this.productos.filter((producto) => producto.activo);
  }

  get comprasPendientes(): number {
    return this.compras.filter((compra) => compra.estado === 'Pendiente').length;
  }

  get totalComprado(): number {
    return this.compras.reduce((total, compra) => total + compra.total, 0);
  }

  get proveedorFormularioValido(): boolean {
    return this.formularioProveedor.nombre.trim().length > 1;
  }

  get totalCompraFormulario(): number {
    return this.redondear(
      this.formularioCompra.lineas.reduce(
        (total, linea) => total + this.subtotalLinea(linea),
        0
      ),
      2
    );
  }

  get compraValida(): boolean {
    if (this.formularioCompra.proveedorId === null) {
      return false;
    }

    const lineas = this.formularioCompra.lineas;
    if (lineas.length === 0) {
      return false;
    }

    const productosUsados = new Set<string>();
    for (const linea of lineas) {
      if (!this.lineaValida(linea)) {
        return false;
      }
      if (productosUsados.has(linea.productoId!)) {
        return false;
      }
      productosUsados.add(linea.productoId!);
    }

    return true;
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.errorCarga = '';

    try {
      const [proveedores, compras, productos] = await Promise.all([
        this.proveedoresService.listar(),
        this.comprasService.listar(),
        this.productosService.listar()
      ]);
      this.proveedores = proveedores;
      this.compras = compras;
      this.productos = productos;
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  productoEsPeso(productoId: string | null): boolean {
    return this.productos.find((producto) => producto.id === productoId)?.tipoVenta === 'Peso';
  }

  lineaEsGramo(linea: LineaCompraFormulario): boolean {
    return !linea.esCaja && linea.esGramo && this.productoEsPeso(linea.productoId);
  }

  pasoCantidad(linea: LineaCompraFormulario): number {
    return this.productoEsPeso(linea.productoId) &&
      !linea.esCaja &&
      !this.lineaEsGramo(linea)
      ? 0.001
      : 1;
  }

  gramosFormulario(linea: LineaCompraFormulario): number {
    const cantidad = Number(linea.cantidad);
    return Number.isFinite(cantidad) && cantidad > 0 ? cantidad : 0;
  }

  gramosCompra(cantidadKg: number): number {
    const cantidad = Number(cantidadKg);
    return Number.isFinite(cantidad) ? Math.round(cantidad * 1000) : 0;
  }

  cantidadNormalizada(linea: LineaCompraFormulario): number {
    const cantidad = Number(linea.cantidad);
    if (!Number.isFinite(cantidad) || cantidad <= 0) {
      return 0;
    }

    // En caja la cantidad son cajas (y el precio ya es por caja).
    // En productos por peso con "Por gramo", los gramos se convierten a kg.
    // Sin "Por gramo", la cantidad ya se carga en la unidad base (unidades o kg).
    if (!this.lineaEsGramo(linea)) {
      return cantidad;
    }

    return this.redondear(cantidad / 1000, 3);
  }

  unidadesPorCaja(productoId: string | null): number | null {
    const producto = this.productos.find((item) => item.id === productoId);
    if (!producto) {
      return null;
    }
    // En productos por unidad son unidades por caja; en productos por peso, gramos por caja.
    return producto.unidadesPorCaja ?? null;
  }

  unidadesPorCajaLinea(linea: LineaCompraFormulario): number | null {
    const valor = linea.unidadesPorCaja;
    if (valor === null || valor === undefined || (valor as unknown) === '') {
      return null;
    }

    const numero = Number(valor);
    if (!Number.isInteger(numero) || numero <= 0) {
      return null;
    }

    return numero;
  }

  margenProducto(productoId: string | null): number | null {
    const producto = this.productos.find((item) => item.id === productoId);
    if (!producto) {
      return null;
    }

    if (producto.gananciaPorcentaje !== null) {
      return producto.gananciaPorcentaje;
    }

    if (producto.precioCosto !== null && producto.precioCosto > 0) {
      return this.redondear(
        ((producto.precio - producto.precioCosto) / producto.precioCosto) * 100,
        2
      );
    }

    return null;
  }

  costoUnitarioLinea(linea: LineaCompraFormulario): number | null {
    if (!linea.esCaja) {
      return null;
    }

    const unidades = this.unidadesPorCajaLinea(linea);
    const precio = Number(linea.precioUnitario);
    if (unidades === null || !Number.isFinite(precio) || precio <= 0) {
      return null;
    }

    const contenido = this.productoEsPeso(linea.productoId) ? unidades / 1000 : unidades;
    if (contenido <= 0) {
      return null;
    }

    return this.redondear(precio / contenido, 2);
  }

  precioPublicoSugerido(linea: LineaCompraFormulario): number | null {
    const costo = this.costoUnitarioLinea(linea);
    const margen = this.margenProducto(linea.productoId);
    if (costo === null || margen === null) {
      return null;
    }

    return this.redondear(costo * (1 + margen / 100), 2);
  }

  subtotalLinea(linea: LineaCompraFormulario): number {
    const cantidad = this.cantidadNormalizada(linea);
    const precio = Number(linea.precioUnitario);
    if (!Number.isFinite(cantidad) || !Number.isFinite(precio) || cantidad <= 0 || precio <= 0) {
      return 0;
    }
    return this.redondear(cantidad * precio, 2);
  }

  ultimaCompraProveedor(proveedorId: string): string | null {
    const comprasProveedor = this.compras.filter((compra) => compra.proveedorId === proveedorId);
    if (comprasProveedor.length === 0) {
      return null;
    }
    return comprasProveedor.reduce(
      (reciente, compra) =>
        new Date(compra.fechaUtc).getTime() > new Date(reciente).getTime()
          ? compra.fechaUtc
          : reciente,
      comprasProveedor[0].fechaUtc
    );
  }

  saldoProveedor(proveedorId: string): number {
    return this.compras
      .filter((compra) => compra.proveedorId === proveedorId && compra.estado === 'Pendiente')
      .reduce((total, compra) => total + compra.total, 0);
  }

  exportarProveedoresCsv(): void {
    if (this.proveedores.length === 0) {
      this.mostrarToast('No hay proveedores para exportar.');
      return;
    }

    descargarCsv(
      `proveedores-${sufijoFechaLocal()}.csv`,
      [
        'Nombre',
        'Rubro',
        'Contacto',
        'Teléfono',
        'Última compra',
        'Saldo pendiente',
        'Estado'
      ],
      this.proveedores.map((proveedor) => {
        const ultimaCompra = this.ultimaCompraProveedor(proveedor.id);
        return [
          proveedor.nombre,
          proveedor.rubro ?? '',
          proveedor.contacto ?? '',
          proveedor.telefono ?? '',
          ultimaCompra ? this.formatearFecha(ultimaCompra) : '',
          this.saldoProveedor(proveedor.id).toFixed(2),
          proveedor.activo ? 'Activo' : 'Inactivo'
        ];
      })
    );

    this.mostrarToast(`Exportados ${this.proveedores.length} proveedores a CSV.`);
  }

  abrirNuevoProveedor(): void {
    this.editandoProveedorId = null;
    this.formularioProveedor = this.proveedorVacio();
    this.errorFormularioProveedor = '';
    this.modalProveedor = true;
  }

  abrirEditarProveedor(proveedor: ProveedorApi): void {
    this.editandoProveedorId = proveedor.id;
    this.formularioProveedor = {
      nombre: proveedor.nombre,
      rubro: proveedor.rubro ?? '',
      contacto: proveedor.contacto ?? '',
      telefono: proveedor.telefono ?? ''
    };
    this.errorFormularioProveedor = '';
    this.modalProveedor = true;
  }

  cerrarProveedor(): void {
    if (this.guardandoProveedor) {
      return;
    }
    this.modalProveedor = false;
  }

  async guardarProveedor(): Promise<void> {
    if (!this.proveedorFormularioValido || this.guardandoProveedor) {
      return;
    }

    this.guardandoProveedor = true;
    this.errorFormularioProveedor = '';

    const payload = {
      nombre: this.formularioProveedor.nombre.trim(),
      rubro: this.formularioProveedor.rubro.trim() || null,
      contacto: this.formularioProveedor.contacto.trim() || null,
      telefono: this.formularioProveedor.telefono.trim() || null
    };

    try {
      if (this.editandoProveedorId === null) {
        const creado = await this.proveedoresService.crear(payload);
        this.proveedores = [creado, ...this.proveedores];
        this.mostrarToast(`Proveedor ${creado.nombre} agregado.`);
      } else {
        const actualizado = await this.proveedoresService.actualizar(
          this.editandoProveedorId,
          payload
        );
        this.proveedores = this.proveedores.map((proveedor) =>
          proveedor.id === actualizado.id ? actualizado : proveedor
        );
        this.mostrarToast(`Proveedor ${actualizado.nombre} actualizado.`);
      }
      this.modalProveedor = false;
      this.pestana = 'proveedores';
    } catch (error) {
      this.errorFormularioProveedor = this.mensajeError(error);
    } finally {
      this.guardandoProveedor = false;
    }
  }

  async cambiarEstadoProveedor(proveedor: ProveedorApi): Promise<void> {
    if (this.procesandoProveedorId !== null) {
      return;
    }

    this.procesandoProveedorId = proveedor.id;
    this.errorOperacion = '';

    try {
      const actualizado = await this.proveedoresService.cambiarEstado(
        proveedor.id,
        !proveedor.activo
      );
      this.proveedores = this.proveedores.map((item) =>
        item.id === actualizado.id ? actualizado : item
      );
      this.mostrarToast(
        `${actualizado.nombre} ${actualizado.activo ? 'reactivado' : 'desactivado'}.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.procesandoProveedorId = null;
    }
  }

  abrirNuevaCompra(proveedor?: ProveedorApi): void {
    this.formularioCompra = this.compraVacia();
    if (proveedor && proveedor.activo) {
      this.formularioCompra.proveedorId = proveedor.id;
    }
    this.errorFormularioCompra = '';
    this.modalCompra = true;
  }

  cerrarCompra(): void {
    if (this.guardandoCompra) {
      return;
    }
    this.modalCompra = false;
  }

  agregarLinea(): void {
    this.formularioCompra.lineas = [
      ...this.formularioCompra.lineas,
      this.lineaVacia()
    ];
  }

  quitarLinea(indice: number): void {
    if (this.formularioCompra.lineas.length <= 1) {
      return;
    }
    this.formularioCompra.lineas = this.formularioCompra.lineas.filter(
      (_, posicion) => posicion !== indice
    );
  }

  cambiarProductoLinea(linea: LineaCompraFormulario, productoId: string | null): void {
    const eraPeso = this.productoEsPeso(linea.productoId);
    linea.productoId = productoId;
    const producto = this.productos.find((item) => item.id === productoId);
    const esPeso = producto?.tipoVenta === 'Peso';

    if (eraPeso !== esPeso) {
      linea.cantidad = null;
    }

    const unidades = this.unidadesPorCaja(productoId);
    linea.unidadesPorCaja = unidades;
    linea.esCaja = unidades !== null;
    // Por defecto los productos por peso se cargan por gramo; el resto, por unidad.
    linea.esGramo = esPeso && !linea.esCaja;

    if (producto) {
      const factorPrecio = unidades !== null ? (esPeso ? unidades / 1000 : unidades) : 1;
      linea.precioUnitario =
        unidades !== null
          ? this.redondear((producto.precioCosto ?? producto.precio) * factorPrecio, 2)
          : producto.precio;
    }
  }

  alCambiarEsCaja(linea: LineaCompraFormulario, esCaja: boolean): void {
    const producto = this.productos.find((item) => item.id === linea.productoId);

    if (!producto) {
      linea.esCaja = false;
      linea.esGramo = false;
      return;
    }

    const esPeso = producto.tipoVenta === 'Peso';
    const cantidad = Number(linea.cantidad);
    const precio = Number(linea.precioUnitario);
    // Si el producto por peso se estaba cargando en kg, se pasa a gramos para
    // poder expresar las cajas en gramos por caja.
    const veniaEnKg = esPeso && !linea.esCaja && !linea.esGramo;

    linea.esCaja = esCaja;
    linea.esGramo = esCaja ? false : esPeso;

    let unidades = this.unidadesPorCajaLinea(linea);
    if (unidades === null) {
      unidades = producto.unidadesPorCaja;
      linea.unidadesPorCaja = unidades;
    }

    if (unidades === null) {
      return;
    }

    // En caja, cantidad son cajas (unidades o gramos según el producto) y el precio es por caja.
    const factorPrecio = esPeso ? unidades / 1000 : unidades;

    if (linea.esCaja) {
      if (Number.isFinite(cantidad) && cantidad > 0) {
        const cantidadBase = veniaEnKg ? cantidad * 1000 : cantidad;
        const cajas = cantidadBase / unidades;
        linea.cantidad = Math.abs(cajas - Math.round(cajas)) < 1e-9 ? cajas : null;
      }

      linea.precioUnitario =
        Number.isFinite(precio) && precio > 0
          ? this.redondear(precio * factorPrecio, 2)
          : this.redondear((producto.precioCosto ?? producto.precio) * factorPrecio, 2);
      return;
    }

    if (Number.isFinite(cantidad) && cantidad > 0) {
      linea.cantidad = this.redondear(cantidad * unidades, 3);
    }

    linea.precioUnitario =
      Number.isFinite(precio) && precio > 0
        ? this.redondear(precio / factorPrecio, 2)
        : producto.precio;
  }

  alCambiarEsGramo(linea: LineaCompraFormulario, esGramo: boolean): void {
    const producto = this.productos.find((item) => item.id === linea.productoId);
    if (!producto || producto.tipoVenta !== 'Peso') {
      linea.esGramo = false;
      return;
    }

    if (esGramo) {
      if (linea.esCaja) {
        this.alCambiarEsCaja(linea, false);
        return;
      }

      const cantidad = Number(linea.cantidad);
      if (Number.isFinite(cantidad) && cantidad > 0) {
        linea.cantidad = this.redondear(cantidad * 1000, 0);
      }
      linea.esGramo = true;
      return;
    }

    // Sin "Por gramo", el producto por peso se carga en kg (su unidad base).
    if (linea.esCaja) {
      linea.esGramo = false;
      return;
    }

    const cantidad = Number(linea.cantidad);
    if (Number.isFinite(cantidad) && cantidad > 0) {
      linea.cantidad = this.redondear(cantidad / 1000, 3);
    }
    linea.esGramo = false;
  }

  async guardarCompra(): Promise<void> {
    if (!this.compraValida || this.guardandoCompra) {
      return;
    }

    this.guardandoCompra = true;
    this.errorFormularioCompra = '';

    const lineas: CrearCompraLineaPayload[] = this.formularioCompra.lineas.map((linea) => ({
      productoId: linea.productoId!,
      cantidad: this.cantidadNormalizada(linea),
      precioUnitario: Number(linea.precioUnitario),
      esCaja: linea.esCaja,
      unidadesPorCaja: linea.esCaja ? this.unidadesPorCajaLinea(linea) : null
    }));

    try {
      const compra = await this.comprasService.crear({
        proveedorId: this.formularioCompra.proveedorId!,
        comprobante: this.formularioCompra.comprobante.trim() || null,
        lineas,
        recibirAhora: this.formularioCompra.recibirAhora
      });
      this.compras = [compra, ...this.compras];
      this.modalCompra = false;
      this.pestana = 'compras';

      // Las compras por caja actualizan costo y precio público, aunque queden pendientes.
      await this.refrescarProductos();

      if (compra.estado === 'Recibida') {
        this.mostrarToast(
          `Compra ${compra.numeroInterno} recibida: se ingresó el stock al inventario.`
        );
      } else {
        this.mostrarToast(`Compra ${compra.numeroInterno} registrada como pendiente.`);
      }
    } catch (error) {
      this.errorFormularioCompra = this.mensajeError(error);
    } finally {
      this.guardandoCompra = false;
    }
  }

  toggleDetalle(compra: CompraApi): void {
    this.compraDetalleId = this.compraDetalleId === compra.id ? null : compra.id;
  }

  async recibirCompra(compra: CompraApi): Promise<void> {
    if (compra.estado === 'Recibida' || this.recibiendoId !== null) {
      return;
    }

    this.recibiendoId = compra.id;
    this.errorOperacion = '';

    try {
      const recibida = await this.comprasService.recibir(compra.id);
      this.compras = this.compras.map((item) =>
        item.id === recibida.id ? recibida : item
      );
      await this.refrescarProductos();
      this.mostrarToast(
        `Compra ${recibida.numeroInterno} recibida: se ingresó el stock al inventario.`
      );
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.recibiendoId = null;
    }
  }

  private async refrescarProductos(): Promise<void> {
    try {
      this.productos = await this.productosService.listar();
    } catch {
      // Si falla la recarga de productos, el inventario igual quedó actualizado en la API.
    }
  }

  private lineaValida(linea: LineaCompraFormulario): boolean {
    if (!linea.productoId) {
      return false;
    }

    const producto = this.productos.find((item) => item.id === linea.productoId);
    const cantidad = Number(linea.cantidad);
    const precio = Number(linea.precioUnitario);

    if (!producto || !Number.isFinite(cantidad) || !Number.isFinite(precio)) {
      return false;
    }

    if (cantidad <= 0 || precio <= 0) {
      return false;
    }

    if (linea.esCaja) {
      return this.unidadesPorCajaLinea(linea) !== null && Number.isInteger(cantidad);
    }

    if (this.lineaEsGramo(linea)) {
      return Number.isInteger(cantidad) && cantidad >= 1;
    }

    if (producto.tipoVenta === 'Peso') {
      // Sin "Por gramo" el producto por peso se carga en kg (hasta 3 decimales).
      return this.redondear(cantidad, 3) === cantidad;
    }

    return Number.isInteger(cantidad);
  }

  private proveedorVacio(): FormularioProveedor {
    return { nombre: '', rubro: '', contacto: '', telefono: '' };
  }

  private lineaVacia(): LineaCompraFormulario {
    return {
      productoId: null,
      cantidad: null,
      precioUnitario: null,
      esCaja: false,
      esGramo: false,
      unidadesPorCaja: null
    };
  }

  private compraVacia(): FormularioCompra {
    return {
      proveedorId: null,
      comprobante: '',
      recibirAhora: false,
      lineas: [this.lineaVacia()]
    };
  }

  private redondear(valor: number, decimales: number): number {
    const factor = 10 ** decimales;
    return Math.round((valor + Number.EPSILON) * factor) / factor;
  }

  private formatearFecha(fechaUtc: string): string {
    const fecha = new Date(fechaUtc);
    const dia = String(fecha.getDate()).padStart(2, '0');
    const mes = String(fecha.getMonth() + 1).padStart(2, '0');
    return `${dia}/${mes}/${fecha.getFullYear()}`;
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
