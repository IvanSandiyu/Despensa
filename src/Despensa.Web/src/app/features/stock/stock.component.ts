import { DatePipe, DecimalPipe } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  MOVIMIENTOS_STOCK,
  MovimientoStock,
  PRODUCTOS,
  Producto,
  TipoMovimiento,
  esHoy
} from '../../core/mock-data';

interface FormularioMovimiento {
  productoId: number;
  tipo: TipoMovimiento;
  cantidad: number | null;
  motivo: string;
}

@Component({
  selector: 'app-stock',
  imports: [DatePipe, DecimalPipe, FormsModule],
  templateUrl: './stock.component.html',
  styleUrl: './stock.component.scss'
})
export class StockComponent {
  productos: Producto[] = PRODUCTOS.map((producto) => ({ ...producto }));
  movimientos: MovimientoStock[] = MOVIMIENTOS_STOCK.map((movimiento) => ({ ...movimiento }));

  busqueda = '';
  tipo: 'Todos' | TipoMovimiento = 'Todos';

  modalAbierto = false;
  formulario: FormularioMovimiento = this.formularioVacio();

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  get alertas(): Producto[] {
    return this.productos.filter((producto) => producto.stock <= producto.stockMinimo);
  }

  get movimientosFiltrados(): MovimientoStock[] {
    const termino = this.busqueda.trim().toLowerCase();

    return this.movimientos.filter((movimiento) => {
      const coincideTexto =
        termino.length === 0 || movimiento.producto.toLowerCase().includes(termino);
      const coincideTipo = this.tipo === 'Todos' || movimiento.tipo === this.tipo;
      return coincideTexto && coincideTipo;
    });
  }

  get movimientosHoy(): number {
    return this.movimientos.filter((movimiento) => esHoy(movimiento.fecha)).length;
  }

  get entradasHoy(): number {
    return this.movimientos
      .filter((movimiento) => movimiento.tipo === 'Entrada' && esHoy(movimiento.fecha))
      .reduce((total, movimiento) => total + movimiento.cantidad, 0);
  }

  get salidasHoy(): number {
    return this.movimientos
      .filter((movimiento) => movimiento.tipo === 'Salida' && esHoy(movimiento.fecha))
      .reduce((total, movimiento) => total + movimiento.cantidad, 0);
  }

  get formularioValido(): boolean {
    return (this.formulario.cantidad ?? 0) > 0 && this.formulario.productoId > 0;
  }

  get productoSeleccionado(): Producto | undefined {
    return this.productos.find((producto) => producto.id === this.formulario.productoId);
  }

  abrirNuevo(): void {
    this.formulario = this.formularioVacio();
    this.modalAbierto = true;
  }

  reponer(producto: Producto): void {
    // Se repone hasta el doble del stock mínimo para salir de la alerta.
    const objetivo = producto.stockMinimo * 2;
    const faltante = Math.max(objetivo - producto.stock, 1);
    this.formulario = {
      productoId: producto.id,
      tipo: 'Entrada',
      cantidad: Math.round(faltante * 100) / 100,
      motivo: 'Reposición de stock'
    };
    this.modalAbierto = true;
  }

  cerrarModal(): void {
    this.modalAbierto = false;
  }

  guardar(): void {
    if (!this.formularioValido) {
      return;
    }

    const producto = this.productos.find((item) => item.id === this.formulario.productoId);
    if (!producto) {
      return;
    }

    const cantidad = Number(this.formulario.cantidad);

    this.productos = this.productos.map((item) => {
      if (item.id !== producto.id) {
        return item;
      }

      let stock = item.stock;
      if (this.formulario.tipo === 'Entrada') {
        stock = item.stock + cantidad;
      } else if (this.formulario.tipo === 'Salida') {
        stock = Math.max(0, item.stock - cantidad);
      } else {
        stock = cantidad;
      }

      return { ...item, stock: Math.round(stock * 100) / 100 };
    });

    this.movimientos = [
      {
        id: Date.now(),
        fecha: new Date().toISOString(),
        producto: producto.nombre,
        tipo: this.formulario.tipo,
        cantidad,
        motivo: this.formulario.motivo.trim() || 'Sin detalle',
        usuario: 'Administrador'
      },
      ...this.movimientos
    ];

    this.modalAbierto = false;
    this.mostrarToast(`Movimiento de ${this.formulario.tipo.toLowerCase()} registrado.`);
  }

  porcentajeStock(producto: Producto): number {
    if (producto.stockMinimo <= 0) {
      return 100;
    }
    return Math.min(100, Math.round((producto.stock / producto.stockMinimo) * 100));
  }

  private formularioVacio(): FormularioMovimiento {
    return {
      productoId: PRODUCTOS[0]?.id ?? 0,
      tipo: 'Entrada',
      cantidad: null,
      motivo: ''
    };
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
