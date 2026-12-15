import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  CLIENTES_FIADO,
  ClienteFiado,
  MOVIMIENTOS_FIADO,
  MovimientoFiado,
  estaVencido
} from '../../core/mock-data';

type FiltroFiado = 'Todos' | 'Con deuda' | 'Vencidos';

@Component({
  selector: 'app-fiado',
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink],
  templateUrl: './fiado.component.html',
  styleUrl: './fiado.component.scss'
})
export class FiadoComponent {
  clientes: ClienteFiado[] = CLIENTES_FIADO.map((cliente) => ({ ...cliente }));
  movimientos: MovimientoFiado[] = MOVIMIENTOS_FIADO.map((movimiento) => ({ ...movimiento }));

  busqueda = '';
  filtro: FiltroFiado = 'Todos';

  modalAbierto = false;
  clienteSeleccionadoId: number | null = null;
  monto: number | null = null;

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  get totalFiado(): number {
    return this.clientes.reduce((total, cliente) => total + cliente.deuda, 0);
  }

  get clientesConDeuda(): number {
    return this.clientes.filter((cliente) => cliente.deuda > 0).length;
  }

  get totalVencido(): number {
    return this.clientes
      .filter((cliente) => cliente.deuda > 0 && estaVencido(cliente.fechaVencimiento))
      .reduce((total, cliente) => total + cliente.deuda, 0);
  }

  get totalCobrado(): number {
    return this.movimientos
      .filter((movimiento) => movimiento.tipo === 'Pago')
      .reduce((total, movimiento) => total + movimiento.monto, 0);
  }

  get filtrados(): ClienteFiado[] {
    const termino = this.busqueda.trim().toLowerCase();

    return this.clientes.filter((cliente) => {
      const coincideTexto =
        termino.length === 0 ||
        cliente.nombre.toLowerCase().includes(termino) ||
        cliente.telefono.includes(termino);
      const coincideFiltro =
        this.filtro === 'Todos' ||
        (this.filtro === 'Con deuda' && cliente.deuda > 0) ||
        (this.filtro === 'Vencidos' && cliente.deuda > 0 && estaVencido(cliente.fechaVencimiento));

      return coincideTexto && coincideFiltro;
    });
  }

  get clienteSeleccionado(): ClienteFiado | undefined {
    return this.clientes.find((cliente) => cliente.id === this.clienteSeleccionadoId);
  }

  get montoValido(): boolean {
    const cliente = this.clienteSeleccionado;
    if (!cliente) {
      return false;
    }
    const monto = this.monto ?? 0;
    return monto > 0 && monto <= cliente.deuda;
  }

  estado(cliente: ClienteFiado): string {
    if (cliente.deuda <= 0) {
      return 'Sin deuda';
    }
    return estaVencido(cliente.fechaVencimiento) ? 'Vencido' : 'Al día';
  }

  abrirPago(cliente: ClienteFiado): void {
    this.clienteSeleccionadoId = cliente.id;
    this.monto = null;
    this.modalAbierto = true;
  }

  cerrarModal(): void {
    this.modalAbierto = false;
  }

  pagarTotal(): void {
    const cliente = this.clienteSeleccionado;
    if (cliente) {
      this.monto = cliente.deuda;
    }
  }

  registrarPago(): void {
    const cliente = this.clienteSeleccionado;
    if (!cliente || !this.montoValido) {
      return;
    }

    const monto = Number(this.monto);
    const nuevaDeuda = Math.round((cliente.deuda - monto) * 100) / 100;

    this.clientes = this.clientes.map((item) =>
      item.id === cliente.id
        ? {
            ...item,
            deuda: Math.max(0, nuevaDeuda),
            fechaVencimiento: nuevaDeuda <= 0 ? null : item.fechaVencimiento
          }
        : item
    );

    this.movimientos = [
      {
        id: Date.now(),
        fecha: new Date().toISOString(),
        cliente: cliente.nombre,
        tipo: 'Pago',
        monto
      },
      ...this.movimientos
    ];

    this.modalAbierto = false;
    this.mostrarToast(`Pago registrado para ${cliente.nombre}.`);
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
