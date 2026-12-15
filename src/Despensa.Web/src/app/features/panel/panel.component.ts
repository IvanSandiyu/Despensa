import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  CLIENTES_FIADO,
  PRODUCTOS,
  VENTAS,
  esHoy,
  estaVencido
} from '../../core/mock-data';

interface AccesoRapido {
  title: string;
  description: string;
  route: string;
  pending?: boolean;
}

@Component({
  selector: 'app-panel',
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './panel.component.html',
  styleUrl: './panel.component.scss'
})
export class PanelComponent {
  readonly hoy = new Date();
  readonly ventasHoy = VENTAS.filter((venta) => venta.estado === 'Cobrada' && esHoy(venta.fecha));
  readonly totalHoy = this.ventasHoy.reduce((total, venta) => total + venta.total, 0);
  readonly ticketsHoy = this.ventasHoy.length;
  readonly ticketPromedio = this.ticketsHoy === 0 ? 0 : this.totalHoy / this.ticketsHoy;
  readonly stockBajo = PRODUCTOS.filter((producto) => producto.stock <= producto.stockMinimo);
  readonly totalProductos = PRODUCTOS.length;
  readonly deudaTotal = CLIENTES_FIADO.reduce((total, cliente) => total + cliente.deuda, 0);
  readonly clientesConDeuda = CLIENTES_FIADO.filter((cliente) => cliente.deuda > 0).length;
  readonly clientesVencidos = CLIENTES_FIADO.filter(
    (cliente) => cliente.deuda > 0 && estaVencido(cliente.fechaVencimiento)
  ).length;
  readonly ultimasVentas = VENTAS.slice(0, 6);

  readonly accesos: AccesoRapido[] = [
    {
      title: 'Productos',
      description: 'Catálogo, códigos de barras, precios y venta por unidad o peso.',
      route: '/admin/productos'
    },
    {
      title: 'Ventas y caja',
      description: 'Cobrar, elegir medio de pago y anular ventas sin borrarlas.',
      route: '/admin/ventas'
    },
    {
      title: 'Stock',
      description: 'Movimientos de entrada, salida y ajuste, con alertas de reposición.',
      route: '/admin/stock'
    },
    {
      title: 'Fiado',
      description: 'Cuentas corrientes de clientes, deudas y registro de pagos.',
      route: '/admin/fiado'
    },
    {
      title: 'Proveedores y compras',
      description: 'Altas de proveedores, compras y recepción de mercadería.',
      route: '/admin/proveedores'
    },
    {
      title: 'Facturación electrónica',
      description: 'Integración con ARCA, planificada para la última etapa.',
      route: '/admin/facturacion',
      pending: true
    }
  ];

  porcentajeStock(producto: { stock: number; stockMinimo: number }): number {
    if (producto.stockMinimo <= 0) {
      return 100;
    }
    return Math.min(100, Math.round((producto.stock / producto.stockMinimo) * 100));
  }
}
