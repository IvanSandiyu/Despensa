import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  ClienteFiadoApi,
  FiadoService,
  MEDIOS_PAGO_FIADO,
  MedioPagoFiado,
  MovimientoFiadoApi,
  TipoMovimientoFiado
} from '../../core/fiado.service';

type FiltroFiado = 'Todos' | 'Con deuda';

interface FormularioCliente {
  nombre: string;
  telefono: string;
}

@Component({
  selector: 'app-fiado',
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink],
  templateUrl: './fiado.component.html',
  styleUrl: './fiado.component.scss'
})
export class FiadoComponent implements OnInit {
  private readonly fiadoService = inject(FiadoService);

  readonly mediosPago = MEDIOS_PAGO_FIADO;

  clientes: ClienteFiadoApi[] = [];
  movimientos: MovimientoFiadoApi[] = [];

  busqueda = '';
  filtro: FiltroFiado = 'Todos';

  cargando = false;
  errorCarga = '';
  errorOperacion = '';

  modalCliente = false;
  editandoId: string | null = null;
  formularioCliente: FormularioCliente = this.clienteVacio();
  guardandoCliente = false;
  errorFormularioCliente = '';

  modalPago = false;
  clienteSeleccionadoId: string | null = null;
  monto: number | null = null;
  medioPago: MedioPagoFiado = 'Efectivo';
  registrandoPago = false;
  errorPago = '';

  procesandoId: string | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  get totalFiado(): number {
    return this.clientes.reduce((total, cliente) => total + cliente.deuda, 0);
  }

  get clientesConDeuda(): number {
    return this.clientes.filter((cliente) => cliente.deuda > 0).length;
  }

  get totalCobrado(): number {
    return this.movimientos
      .filter((movimiento) => movimiento.tipo === 'Pago')
      .reduce((total, movimiento) => total + movimiento.monto, 0);
  }

  get filtrados(): ClienteFiadoApi[] {
    const termino = this.busqueda.trim().toLowerCase();

    return this.clientes.filter((cliente) => {
      const coincideTexto =
        termino.length === 0 ||
        cliente.nombre.toLowerCase().includes(termino) ||
        (cliente.telefono ?? '').toLowerCase().includes(termino);
      const coincideFiltro = this.filtro === 'Todos' || (this.filtro === 'Con deuda' && cliente.deuda > 0);

      return coincideTexto && coincideFiltro;
    });
  }

  get clienteSeleccionado(): ClienteFiadoApi | undefined {
    return this.clientes.find((cliente) => cliente.id === this.clienteSeleccionadoId);
  }

  get clienteFormularioValido(): boolean {
    return this.formularioCliente.nombre.trim().length > 1;
  }

  get montoValido(): boolean {
    const cliente = this.clienteSeleccionado;
    if (!cliente) {
      return false;
    }

    const monto = Number(this.monto);
    return Number.isFinite(monto) && monto > 0 && monto <= cliente.deuda;
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.errorCarga = '';

    try {
      const [clientes, movimientos] = await Promise.all([
        this.fiadoService.listarClientes(),
        this.fiadoService.listarMovimientos()
      ]);
      this.clientes = clientes;
      this.movimientos = movimientos;
    } catch (error) {
      this.errorCarga = this.mensajeError(error);
    } finally {
      this.cargando = false;
    }
  }

  estado(cliente: ClienteFiadoApi): string {
    return cliente.deuda > 0 ? 'Con deuda' : 'Sin deuda';
  }

  etiquetaMovimiento(tipo: TipoMovimientoFiado): string {
    switch (tipo) {
      case 'VentaFiada':
        return 'Venta fiada';
      case 'AnulacionVenta':
        return 'Anulación';
      case 'Condonacion':
        return 'Condonación';
      default:
        return 'Pago';
    }
  }

  abrirNuevoCliente(): void {
    this.editandoId = null;
    this.formularioCliente = this.clienteVacio();
    this.errorFormularioCliente = '';
    this.modalCliente = true;
  }

  abrirEditarCliente(cliente: ClienteFiadoApi): void {
    this.editandoId = cliente.id;
    this.formularioCliente = {
      nombre: cliente.nombre,
      telefono: cliente.telefono ?? ''
    };
    this.errorFormularioCliente = '';
    this.modalCliente = true;
  }

  cerrarModalCliente(): void {
    if (this.guardandoCliente) {
      return;
    }
    this.modalCliente = false;
  }

  async guardarCliente(): Promise<void> {
    if (!this.clienteFormularioValido || this.guardandoCliente) {
      return;
    }

    this.guardandoCliente = true;
    this.errorFormularioCliente = '';

    const payload = {
      nombre: this.formularioCliente.nombre.trim(),
      telefono: this.formularioCliente.telefono.trim() || null
    };

    try {
      if (this.editandoId === null) {
        const creado = await this.fiadoService.crearCliente(payload);
        this.clientes = [creado, ...this.clientes];
        this.mostrarToast(`Cliente ${creado.nombre} agregado.`);
      } else {
        const actualizado = await this.fiadoService.actualizarCliente(this.editandoId, payload);
        this.reemplazarCliente(actualizado);
        this.mostrarToast(`Cliente ${actualizado.nombre} actualizado.`);
      }
      this.modalCliente = false;
    } catch (error) {
      this.errorFormularioCliente = this.mensajeError(error);
    } finally {
      this.guardandoCliente = false;
    }
  }

  async cambiarEstadoCliente(cliente: ClienteFiadoApi): Promise<void> {
    if (this.procesandoId !== null) {
      return;
    }

    this.procesandoId = cliente.id;
    this.errorOperacion = '';

    try {
      const actualizado = await this.fiadoService.cambiarEstado(cliente.id, !cliente.activo);
      this.reemplazarCliente(actualizado);
      this.mostrarToast(`${actualizado.nombre} ${actualizado.activo ? 'reactivado' : 'desactivado'}.`);
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.procesandoId = null;
    }
  }

  abrirPago(cliente: ClienteFiadoApi): void {
    this.clienteSeleccionadoId = cliente.id;
    this.monto = null;
    this.medioPago = 'Efectivo';
    this.errorPago = '';
    this.modalPago = true;
  }

  cerrarModalPago(): void {
    if (this.registrandoPago) {
      return;
    }
    this.modalPago = false;
  }

  pagarTotal(): void {
    const cliente = this.clienteSeleccionado;
    if (cliente) {
      this.monto = cliente.deuda;
    }
  }

  async registrarPago(): Promise<void> {
    const cliente = this.clienteSeleccionado;
    if (!cliente || !this.montoValido || this.registrandoPago) {
      return;
    }

    this.registrandoPago = true;
    this.errorPago = '';

    try {
      const resultado = await this.fiadoService.registrarPago(cliente.id, {
        monto: Number(this.monto),
        medioPago: this.medioPago
      });
      this.reemplazarCliente(resultado.cliente);
      this.movimientos = [
        resultado.movimiento,
        ...this.movimientos.filter((movimiento) => movimiento.id !== resultado.movimiento.id)
      ];
      this.modalPago = false;
      this.mostrarToast(`Pago de ${this.formatearMoneda(resultado.movimiento.monto)} registrado para ${cliente.nombre}.`);
    } catch (error) {
      this.errorPago = this.mensajeError(error);
    } finally {
      this.registrandoPago = false;
    }
  }

  async cancelarDeuda(cliente: ClienteFiadoApi): Promise<void> {
    if (cliente.deuda <= 0 || this.procesandoId !== null) {
      return;
    }
    if (!confirm(`¿Cancelar toda la deuda de ${cliente.nombre} (${this.formatearMoneda(cliente.deuda)})? Se registrará una condonación en el historial.`)) {
      return;
    }

    this.procesandoId = cliente.id;
    this.errorOperacion = '';

    try {
      const resultado = await this.fiadoService.condonarDeuda(cliente.id);
      this.reemplazarCliente(resultado.cliente);
      this.movimientos = [
        resultado.movimiento,
        ...this.movimientos.filter((movimiento) => movimiento.id !== resultado.movimiento.id)
      ];
      this.mostrarToast(`Deuda de ${cliente.nombre} cancelada (condonación registrada).`);
    } catch (error) {
      this.errorOperacion = this.mensajeError(error);
    } finally {
      this.procesandoId = null;
    }
  }

  private reemplazarCliente(actualizado: ClienteFiadoApi): void {
    this.clientes = this.clientes.map((cliente) => (cliente.id === actualizado.id ? actualizado : cliente));
  }

  private clienteVacio(): FormularioCliente {
    return { nombre: '', telefono: '' };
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
    }, 2600);
  }
}
