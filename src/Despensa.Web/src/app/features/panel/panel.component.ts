import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ReportesService, ResumenNegocio } from '../../core/reportes.service';

interface AccesoRapido {
  title: string;
  description: string;
  route: string;
  pending?: boolean;
}

@Component({
  selector: 'app-panel',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, RouterLink],
  templateUrl: './panel.component.html',
  styleUrl: './panel.component.scss'
})
export class PanelComponent implements OnInit {
  private readonly reportesService = inject(ReportesService);

  cargando = false;
  error = '';
  resumen: ResumenNegocio | null = null;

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

  async ngOnInit(): Promise<void> {
    await this.cargar();
  }

  async cargar(): Promise<void> {
    this.cargando = true;
    this.error = '';

    try {
      this.resumen = await this.reportesService.obtenerResumen();
    } catch (error) {
      this.error = error instanceof Error ? error.message : 'No se pudo cargar el resumen.';
    } finally {
      this.cargando = false;
    }
  }

  porcentajeStock(producto: { stockActual: number; stockMinimo: number }): number {
    if (producto.stockMinimo <= 0) {
      return 100;
    }

    return Math.min(100, Math.round((producto.stockActual / producto.stockMinimo) * 100));
  }

  porcentajeBarra(valor: number, maximo: number): number {
    if (maximo <= 0) {
      return 0;
    }

    return Math.max(4, Math.round((valor / maximo) * 100));
  }

  get maximoVentaDia(): number {
    return Math.max(0, ...(this.resumen?.ventasUltimos7Dias.map((dia) => dia.total) ?? [0]));
  }

  get maximoMedioPago(): number {
    return Math.max(0, ...(this.resumen?.ventasPorMedioPago.map((medio) => medio.total) ?? [0]));
  }
}
