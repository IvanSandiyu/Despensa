import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

interface Requisito {
  nombre: string;
  detalle: string;
  estado: string;
}

@Component({
  selector: 'app-facturacion',
  imports: [RouterLink],
  templateUrl: './facturacion.component.html',
  styleUrl: './facturacion.component.scss'
})
export class FacturacionComponent {
  readonly requisitos: Requisito[] = [
    {
      nombre: 'Inscripción en ARCA',
      detalle: 'CUIT y punto de venta habilitado para emitir factura electrónica.',
      estado: 'Sin configurar'
    },
    {
      nombre: 'Certificado digital',
      detalle: 'Certificado de producción asociado al punto de venta.',
      estado: 'Pendiente'
    },
    {
      nombre: 'Interfaz de facturación',
      detalle: 'Contrato propio para que el resto del sistema no dependa de ARCA ni de un proveedor.',
      estado: 'Planificada'
    },
    {
      nombre: 'Web service de ARCA',
      detalle: 'Primero homologación, después producción. Es el último módulo del roadmap.',
      estado: 'No iniciado'
    }
  ];

  readonly estados = [
    { label: 'Proveedor activo', value: 'Ninguno (interfaz sin implementar)' },
    { label: 'Punto de venta', value: 'Sin asignar' },
    { label: 'Último comprobante', value: '—' },
    { label: 'Último CAE', value: '—' }
  ];
}
