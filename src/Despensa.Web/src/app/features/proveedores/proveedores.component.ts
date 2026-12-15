import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { COMPRAS, Compra, EstadoCompra, PROVEEDORES, Proveedor } from '../../core/mock-data';

type Pestana = 'proveedores' | 'compras';

interface FormularioProveedor {
  nombre: string;
  rubro: string;
  contacto: string;
  telefono: string;
}

interface FormularioCompra {
  proveedorId: number | null;
  comprobante: string;
  total: number | null;
  estado: EstadoCompra;
}

@Component({
  selector: 'app-proveedores',
  imports: [CurrencyPipe, DatePipe, FormsModule],
  templateUrl: './proveedores.component.html',
  styleUrl: './proveedores.component.scss'
})
export class ProveedoresComponent {
  proveedores: Proveedor[] = PROVEEDORES.map((proveedor) => ({ ...proveedor }));
  compras: Compra[] = COMPRAS.map((compra) => ({ ...compra }));
  pestana: Pestana = 'proveedores';

  modalProveedor = false;
  formularioProveedor: FormularioProveedor = this.proveedorVacio();

  modalCompra = false;
  formularioCompra: FormularioCompra = this.compraVacio();

  toast = '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  get proveedoresActivos(): number {
    return this.proveedores.filter((proveedor) => proveedor.activo).length;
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

  get compraValida(): boolean {
    return this.formularioCompra.proveedorId !== null && (this.formularioCompra.total ?? 0) > 0;
  }

  abrirNuevoProveedor(): void {
    this.formularioProveedor = this.proveedorVacio();
    this.modalProveedor = true;
  }

  cerrarProveedor(): void {
    this.modalProveedor = false;
  }

  guardarProveedor(): void {
    if (!this.proveedorFormularioValido) {
      return;
    }

    const proveedor: Proveedor = {
      id: Date.now(),
      nombre: this.formularioProveedor.nombre.trim(),
      rubro: this.formularioProveedor.rubro.trim() || 'Sin rubro',
      contacto: this.formularioProveedor.contacto.trim() || '—',
      telefono: this.formularioProveedor.telefono.trim() || '—',
      ultimaCompra: null,
      saldo: 0,
      activo: true
    };

    this.proveedores = [proveedor, ...this.proveedores];
    this.modalProveedor = false;
    this.pestana = 'proveedores';
    this.mostrarToast('Proveedor agregado.');
  }

  abrirNuevaCompra(proveedor?: Proveedor): void {
    this.formularioCompra = this.compraVacio();
    if (proveedor) {
      this.formularioCompra.proveedorId = proveedor.id;
    }
    this.modalCompra = true;
  }

  cerrarCompra(): void {
    this.modalCompra = false;
  }

  guardarCompra(): void {
    if (!this.compraValida) {
      return;
    }

    const proveedor = this.proveedores.find(
      (item) => item.id === this.formularioCompra.proveedorId
    );
    if (!proveedor) {
      return;
    }

    const total = Number(this.formularioCompra.total);
    const ahora = new Date().toISOString();

    const compra: Compra = {
      id: Date.now(),
      fecha: ahora,
      proveedor: proveedor.nombre,
      comprobante: this.formularioCompra.comprobante.trim() || 'Sin comprobante',
      items: 1,
      total,
      estado: this.formularioCompra.estado
    };

    this.compras = [compra, ...this.compras];
    this.proveedores = this.proveedores.map((item) =>
      item.id === proveedor.id
        ? {
            ...item,
            ultimaCompra: ahora,
            saldo:
              this.formularioCompra.estado === 'Pendiente' ? item.saldo + total : item.saldo
          }
        : item
    );

    this.modalCompra = false;
    this.pestana = 'compras';
    this.mostrarToast(`Compra registrada para ${proveedor.nombre}.`);
  }

  marcarRecibida(compra: Compra): void {
    if (compra.estado === 'Recibida') {
      return;
    }

    this.compras = this.compras.map((item) =>
      item.id === compra.id ? { ...item, estado: 'Recibida' } : item
    );
    this.mostrarToast(`Compra ${compra.comprobante} marcada como recibida.`);
  }

  private proveedorVacio(): FormularioProveedor {
    return { nombre: '', rubro: '', contacto: '', telefono: '' };
  }

  private compraVacio(): FormularioCompra {
    return { proveedorId: null, comprobante: '', total: null, estado: 'Pendiente' };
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
