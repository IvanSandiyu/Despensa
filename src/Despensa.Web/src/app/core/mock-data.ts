/**
 * Datos de demostración para los paneles.
 * Todo es local: todavía no hay llamadas al backend.
 */

export type TipoVenta = 'Unidad' | 'Peso';
export type TipoMovimiento = 'Entrada' | 'Salida' | 'Ajuste';
export type MedioPago = 'Efectivo' | 'Tarjeta' | 'Transferencia' | 'Fiado';
export type EstadoVenta = 'Cobrada' | 'Anulada';
export type EstadoCompra = 'Recibida' | 'Pendiente';

export interface Producto {
  id: number;
  nombre: string;
  codigoBarras: string;
  categoria: string;
  precio: number;
  stock: number;
  stockMinimo: number;
  tipoVenta: TipoVenta;
  activo: boolean;
}

export interface Venta {
  id: number;
  numero: string;
  fecha: string;
  cliente: string;
  items: number;
  total: number;
  medioPago: MedioPago;
  estado: EstadoVenta;
}

export interface MovimientoStock {
  id: number;
  fecha: string;
  producto: string;
  tipo: TipoMovimiento;
  cantidad: number;
  motivo: string;
  usuario: string;
}

export interface ClienteFiado {
  id: number;
  nombre: string;
  telefono: string;
  deuda: number;
  fechaVencimiento: string | null;
}

export interface MovimientoFiado {
  id: number;
  fecha: string;
  cliente: string;
  tipo: 'Venta fiada' | 'Pago';
  monto: number;
}

export interface Proveedor {
  id: number;
  nombre: string;
  rubro: string;
  contacto: string;
  telefono: string;
  ultimaCompra: string | null;
  saldo: number;
  activo: boolean;
}

export interface Compra {
  id: number;
  fecha: string;
  proveedor: string;
  comprobante: string;
  items: number;
  total: number;
  estado: EstadoCompra;
}

export const CATEGORIAS = [
  'Almacén',
  'Bebidas',
  'Lácteos',
  'Fiambrería',
  'Limpieza',
  'Panadería'
] as const;

const ahora = new Date();

function haceMinutos(minutos: number): string {
  return new Date(ahora.getTime() - minutos * 60_000).toISOString();
}

function haceDias(dias: number, horas = 0): string {
  return new Date(ahora.getTime() - (dias * 24 + horas) * 3_600_000).toISOString();
}

function fechaEnDias(dias: number): string {
  return new Date(ahora.getTime() + dias * 86_400_000).toISOString().slice(0, 10);
}

export function esHoy(fecha: string): boolean {
  const valor = new Date(fecha);
  const hoy = new Date();
  return (
    valor.getFullYear() === hoy.getFullYear() &&
    valor.getMonth() === hoy.getMonth() &&
    valor.getDate() === hoy.getDate()
  );
}

export function estaVencido(fechaVencimiento: string | null): boolean {
  if (!fechaVencimiento) {
    return false;
  }
  return new Date(`${fechaVencimiento}T23:59:59`).getTime() < Date.now();
}

export const PRODUCTOS: Producto[] = [
  {
    id: 1,
    nombre: 'Yerba mate Playadito 1 kg',
    codigoBarras: '7790072000011',
    categoria: 'Almacén',
    precio: 5200,
    stock: 24,
    stockMinimo: 8,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 2,
    nombre: 'Aceite de girasol Natura 1,5 L',
    codigoBarras: '7791234567890',
    categoria: 'Almacén',
    precio: 4100,
    stock: 12,
    stockMinimo: 6,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 3,
    nombre: 'Leche entera La Serenísima 1 L',
    codigoBarras: '7790742000018',
    categoria: 'Lácteos',
    precio: 1750,
    stock: 6,
    stockMinimo: 10,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 4,
    nombre: 'Pan lactal Bimbo 500 g',
    codigoBarras: '7791745000012',
    categoria: 'Panadería',
    precio: 2900,
    stock: 9,
    stockMinimo: 5,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 5,
    nombre: 'Arroz Gallo Oro 1 kg',
    codigoBarras: '7790070000017',
    categoria: 'Almacén',
    precio: 2350,
    stock: 18,
    stockMinimo: 6,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 6,
    nombre: 'Azúcar Ledesma 1 kg',
    codigoBarras: '7791234000014',
    categoria: 'Almacén',
    precio: 1900,
    stock: 4,
    stockMinimo: 8,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 7,
    nombre: 'Fideos Marolio 500 g',
    codigoBarras: '7791234000021',
    categoria: 'Almacén',
    precio: 1250,
    stock: 32,
    stockMinimo: 10,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 8,
    nombre: 'Café La Virginia 500 g',
    codigoBarras: '7791234000038',
    categoria: 'Almacén',
    precio: 7800,
    stock: 7,
    stockMinimo: 4,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 9,
    nombre: 'Gaseosa Coca-Cola 2,25 L',
    codigoBarras: '7791234000045',
    categoria: 'Bebidas',
    precio: 3300,
    stock: 15,
    stockMinimo: 6,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 10,
    nombre: 'Agua mineral 500 ml',
    codigoBarras: '7791234000052',
    categoria: 'Bebidas',
    precio: 900,
    stock: 40,
    stockMinimo: 12,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 11,
    nombre: 'Queso cremoso',
    codigoBarras: '2000000000011',
    categoria: 'Fiambrería',
    precio: 8900,
    stock: 3.4,
    stockMinimo: 2,
    tipoVenta: 'Peso',
    activo: true
  },
  {
    id: 12,
    nombre: 'Jamón cocido',
    codigoBarras: '2000000000028',
    categoria: 'Fiambrería',
    precio: 12500,
    stock: 1.8,
    stockMinimo: 2,
    tipoVenta: 'Peso',
    activo: true
  },
  {
    id: 13,
    nombre: 'Detergente Ala 500 ml',
    codigoBarras: '7791234000069',
    categoria: 'Limpieza',
    precio: 2100,
    stock: 11,
    stockMinimo: 4,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 14,
    nombre: 'Papel higiénico 4 rollos',
    codigoBarras: '7791234000076',
    categoria: 'Limpieza',
    precio: 2650,
    stock: 2,
    stockMinimo: 6,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 15,
    nombre: 'Huevos color docena',
    codigoBarras: '7791234000083',
    categoria: 'Almacén',
    precio: 3400,
    stock: 13,
    stockMinimo: 5,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 16,
    nombre: 'Sal fina 500 g',
    codigoBarras: '7791234000090',
    categoria: 'Almacén',
    precio: 750,
    stock: 0,
    stockMinimo: 4,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 17,
    nombre: 'Manteca Sancor 200 g',
    codigoBarras: '7791234000106',
    categoria: 'Lácteos',
    precio: 2300,
    stock: 5,
    stockMinimo: 4,
    tipoVenta: 'Unidad',
    activo: true
  },
  {
    id: 18,
    nombre: 'Yogur Ser 1 kg',
    codigoBarras: '7791234000113',
    categoria: 'Lácteos',
    precio: 2800,
    stock: 8,
    stockMinimo: 4,
    tipoVenta: 'Unidad',
    activo: true
  }
];

export const VENTAS: Venta[] = [
  {
    id: 1,
    numero: 'V-001245',
    fecha: haceMinutos(12),
    cliente: 'Consumidor final',
    items: 4,
    total: 13150,
    medioPago: 'Efectivo',
    estado: 'Cobrada'
  },
  {
    id: 2,
    numero: 'V-001244',
    fecha: haceMinutos(38),
    cliente: 'María González',
    items: 2,
    total: 8100,
    medioPago: 'Fiado',
    estado: 'Cobrada'
  },
  {
    id: 3,
    numero: 'V-001243',
    fecha: haceMinutos(74),
    cliente: 'Consumidor final',
    items: 6,
    total: 18720,
    medioPago: 'Tarjeta',
    estado: 'Cobrada'
  },
  {
    id: 4,
    numero: 'V-001242',
    fecha: haceMinutos(126),
    cliente: 'Consumidor final',
    items: 1,
    total: 5200,
    medioPago: 'Transferencia',
    estado: 'Cobrada'
  },
  {
    id: 5,
    numero: 'V-001241',
    fecha: haceMinutos(188),
    cliente: 'Carlos Pereyra',
    items: 3,
    total: 9450,
    medioPago: 'Fiado',
    estado: 'Cobrada'
  },
  {
    id: 6,
    numero: 'V-001240',
    fecha: haceDias(1, 1),
    cliente: 'Consumidor final',
    items: 5,
    total: 11200,
    medioPago: 'Efectivo',
    estado: 'Cobrada'
  },
  {
    id: 7,
    numero: 'V-001239',
    fecha: haceDias(1, 3),
    cliente: 'Lucía Fernández',
    items: 2,
    total: 5780,
    medioPago: 'Fiado',
    estado: 'Cobrada'
  },
  {
    id: 8,
    numero: 'V-001238',
    fecha: haceDias(1, 5),
    cliente: 'Consumidor final',
    items: 3,
    total: 6950,
    medioPago: 'Tarjeta',
    estado: 'Anulada'
  }
];

export const MOVIMIENTOS_STOCK: MovimientoStock[] = [
  {
    id: 1,
    fecha: haceMinutos(20),
    producto: 'Yerba mate Playadito 1 kg',
    tipo: 'Salida',
    cantidad: 2,
    motivo: 'Venta V-001245',
    usuario: 'Administrador'
  },
  {
    id: 2,
    fecha: haceMinutos(95),
    producto: 'Leche entera La Serenísima 1 L',
    tipo: 'Entrada',
    cantidad: 12,
    motivo: 'Recepción de compra FC A-0001-000482',
    usuario: 'Administrador'
  },
  {
    id: 3,
    fecha: haceMinutos(150),
    producto: 'Queso cremoso',
    tipo: 'Ajuste',
    cantidad: 3.4,
    motivo: 'Conteo físico de fiambrería',
    usuario: 'Administrador'
  },
  {
    id: 4,
    fecha: haceMinutos(210),
    producto: 'Azúcar Ledesma 1 kg',
    tipo: 'Salida',
    cantidad: 4,
    motivo: 'Venta V-001243',
    usuario: 'Administrador'
  },
  {
    id: 5,
    fecha: haceDias(1, 2),
    producto: 'Agua mineral 500 ml',
    tipo: 'Entrada',
    cantidad: 24,
    motivo: 'Recepción de compra FC B-0002-000117',
    usuario: 'Administrador'
  },
  {
    id: 6,
    fecha: haceDias(1, 4),
    producto: 'Jamón cocido',
    tipo: 'Salida',
    cantidad: 0.6,
    motivo: 'Venta V-001241',
    usuario: 'Administrador'
  },
  {
    id: 7,
    fecha: haceDias(2),
    producto: 'Papel higiénico 4 rollos',
    tipo: 'Salida',
    cantidad: 6,
    motivo: 'Venta V-001236',
    usuario: 'Administrador'
  },
  {
    id: 8,
    fecha: haceDias(2, 3),
    producto: 'Sal fina 500 g',
    tipo: 'Salida',
    cantidad: 8,
    motivo: 'Venta V-001234',
    usuario: 'Administrador'
  },
  {
    id: 9,
    fecha: haceDias(3),
    producto: 'Café La Virginia 500 g',
    tipo: 'Entrada',
    cantidad: 10,
    motivo: 'Recepción de compra FC A-0001-000471',
    usuario: 'Administrador'
  },
  {
    id: 10,
    fecha: haceDias(3, 5),
    producto: 'Gaseosa Coca-Cola 2,25 L',
    tipo: 'Ajuste',
    cantidad: 15,
    motivo: 'Conteo físico de bebidas',
    usuario: 'Administrador'
  }
];

export const CLIENTES_FIADO: ClienteFiado[] = [
  {
    id: 1,
    nombre: 'María González',
    telefono: '11 5555-2301',
    deuda: 12450,
    fechaVencimiento: fechaEnDias(-6)
  },
  {
    id: 2,
    nombre: 'Carlos Pereyra',
    telefono: '11 5555-8842',
    deuda: 8200,
    fechaVencimiento: fechaEnDias(4)
  },
  {
    id: 3,
    nombre: 'Lucía Fernández',
    telefono: '11 5555-1290',
    deuda: 5780,
    fechaVencimiento: fechaEnDias(9)
  },
  {
    id: 4,
    nombre: 'Roberto Díaz',
    telefono: '11 5555-6634',
    deuda: 0,
    fechaVencimiento: null
  },
  {
    id: 5,
    nombre: 'Ana Suárez',
    telefono: '11 5555-4417',
    deuda: 3200,
    fechaVencimiento: fechaEnDias(-2)
  }
];

export const MOVIMIENTOS_FIADO: MovimientoFiado[] = [
  {
    id: 1,
    fecha: haceMinutos(38),
    cliente: 'María González',
    tipo: 'Venta fiada',
    monto: 8100
  },
  {
    id: 2,
    fecha: haceDias(1),
    cliente: 'Ana Suárez',
    tipo: 'Pago',
    monto: 4500
  },
  {
    id: 3,
    fecha: haceDias(1, 3),
    cliente: 'Lucía Fernández',
    tipo: 'Venta fiada',
    monto: 5780
  },
  {
    id: 4,
    fecha: haceDias(2),
    cliente: 'Carlos Pereyra',
    tipo: 'Pago',
    monto: 3000
  },
  {
    id: 5,
    fecha: haceDias(2, 4),
    cliente: 'María González',
    tipo: 'Venta fiada',
    monto: 4350
  }
];

export const PROVEEDORES: Proveedor[] = [
  {
    id: 1,
    nombre: 'Distribuidora del Sur',
    rubro: 'Almacén',
    contacto: 'Jorge Medina',
    telefono: '11 4444-1200',
    ultimaCompra: haceDias(1, 1),
    saldo: 84500,
    activo: true
  },
  {
    id: 2,
    nombre: 'Lácteos La Pradera',
    rubro: 'Lácteos',
    contacto: 'Silvia Ríos',
    telefono: '11 4444-2311',
    ultimaCompra: haceDias(1, 2),
    saldo: 0,
    activo: true
  },
  {
    id: 3,
    nombre: 'Bebidas del Oeste',
    rubro: 'Bebidas',
    contacto: 'Martín Acosta',
    telefono: '11 4444-9080',
    ultimaCompra: haceDias(3, 2),
    saldo: 32600,
    activo: true
  },
  {
    id: 4,
    nombre: 'Fiambres San Martín',
    rubro: 'Fiambrería',
    contacto: 'Elena Paz',
    telefono: '11 4444-7733',
    ultimaCompra: haceDias(4),
    saldo: 18900,
    activo: true
  },
  {
    id: 5,
    nombre: 'Limpieza Total',
    rubro: 'Limpieza',
    contacto: 'Diego Ferrer',
    telefono: '11 4444-5522',
    ultimaCompra: haceDias(9),
    saldo: 0,
    activo: false
  }
];

export const COMPRAS: Compra[] = [
  {
    id: 1,
    fecha: haceDias(1, 1),
    proveedor: 'Distribuidora del Sur',
    comprobante: 'FC A-0001-000482',
    items: 18,
    total: 84500,
    estado: 'Pendiente'
  },
  {
    id: 2,
    fecha: haceDias(1, 2),
    proveedor: 'Lácteos La Pradera',
    comprobante: 'FC B-0002-000117',
    items: 9,
    total: 42300,
    estado: 'Recibida'
  },
  {
    id: 3,
    fecha: haceDias(3, 2),
    proveedor: 'Bebidas del Oeste',
    comprobante: 'FC A-0003-000204',
    items: 12,
    total: 32600,
    estado: 'Recibida'
  },
  {
    id: 4,
    fecha: haceDias(4),
    proveedor: 'Fiambres San Martín',
    comprobante: 'FC C-0004-000091',
    items: 5,
    total: 18900,
    estado: 'Recibida'
  },
  {
    id: 5,
    fecha: haceDias(9),
    proveedor: 'Limpieza Total',
    comprobante: 'FC B-0005-000076',
    items: 7,
    total: 15400,
    estado: 'Recibida'
  },
  {
    id: 6,
    fecha: haceDias(12),
    proveedor: 'Distribuidora del Sur',
    comprobante: 'FC A-0001-000471',
    items: 22,
    total: 96700,
    estado: 'Recibida'
  }
];
