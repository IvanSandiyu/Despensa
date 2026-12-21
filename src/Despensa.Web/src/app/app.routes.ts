import { Routes } from '@angular/router';
import { authGuard, loginRedirectGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [loginRedirectGuard],
    loadComponent: () =>
      import('./features/login/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'admin',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/admin/admin-layout.component').then((m) => m.AdminLayoutComponent),
    children: [
      {
        path: '',
        title: 'Panel · Despensa Teo',
        data: { kicker: 'General', title: 'Panel' },
        loadComponent: () =>
          import('./features/panel/panel.component').then((m) => m.PanelComponent)
      },
      {
        path: 'productos',
        title: 'Productos · Despensa Teo',
        data: { kicker: 'Catálogo', title: 'Productos' },
        loadComponent: () =>
          import('./features/productos/productos.component').then((m) => m.ProductosComponent)
      },
      {
        path: 'ventas',
        title: 'Ventas y caja · Despensa Teo',
        data: { kicker: 'Operación', title: 'Ventas y caja' },
        loadComponent: () =>
          import('./features/ventas/ventas.component').then((m) => m.VentasComponent)
      },
      {
        path: 'stock',
        title: 'Stock · Despensa Teo',
        data: { kicker: 'Inventario', title: 'Stock' },
        loadComponent: () =>
          import('./features/stock/stock.component').then((m) => m.StockComponent)
      },
      {
        path: 'fiado',
        title: 'Fiado · Despensa Teo',
        data: { kicker: 'Cuentas corrientes', title: 'Fiado' },
        loadComponent: () =>
          import('./features/fiado/fiado.component').then((m) => m.FiadoComponent)
      },
      {
        path: 'proveedores',
        title: 'Proveedores y compras · Despensa Teo',
        data: { kicker: 'Abastecimiento', title: 'Proveedores y compras' },
        loadComponent: () =>
          import('./features/proveedores/proveedores.component').then(
            (m) => m.ProveedoresComponent
          )
      },
      {
        path: 'facturacion',
        title: 'Facturación electrónica · Despensa Teo',
        data: { kicker: 'ARCA', title: 'Facturación electrónica' },
        loadComponent: () =>
          import('./features/facturacion/facturacion.component').then(
            (m) => m.FacturacionComponent
          )
      }
    ]
  },
  { path: '', pathMatch: 'full', redirectTo: 'admin' },
  { path: '**', redirectTo: 'admin' }
];
