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
        data: { kicker: 'General', title: 'Panel' },
        loadComponent: () =>
          import('./features/panel/panel.component').then((m) => m.PanelComponent)
      },
      {
        path: 'productos',
        data: { kicker: 'Catálogo', title: 'Productos' },
        loadComponent: () =>
          import('./features/productos/productos.component').then((m) => m.ProductosComponent)
      },
      {
        path: 'ventas',
        data: { kicker: 'Operación', title: 'Ventas y caja' },
        loadComponent: () =>
          import('./features/ventas/ventas.component').then((m) => m.VentasComponent)
      },
      {
        path: 'stock',
        data: { kicker: 'Inventario', title: 'Stock' },
        loadComponent: () =>
          import('./features/stock/stock.component').then((m) => m.StockComponent)
      },
      {
        path: 'fiado',
        data: { kicker: 'Cuentas corrientes', title: 'Fiado' },
        loadComponent: () =>
          import('./features/fiado/fiado.component').then((m) => m.FiadoComponent)
      },
      {
        path: 'proveedores',
        data: { kicker: 'Abastecimiento', title: 'Proveedores y compras' },
        loadComponent: () =>
          import('./features/proveedores/proveedores.component').then(
            (m) => m.ProveedoresComponent
          )
      },
      {
        path: 'facturacion',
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
