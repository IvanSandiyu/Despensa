import { Component, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../core/auth.service';

interface NavItem {
  label: string;
  route: string;
  paths: string[];
  exact?: boolean;
}

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './admin-layout.component.html',
  styleUrl: './admin-layout.component.scss'
})
export class AdminLayoutComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly session = this.authService.session;
  readonly pageTitle = signal('Panel');
  readonly pageKicker = signal('General');

  readonly navItems: NavItem[] = [
    {
      label: 'Panel',
      route: '/admin',
      exact: true,
      paths: ['M4 4h6v6H4z', 'M14 4h6v6h-6z', 'M4 14h6v6H4z', 'M14 14h6v6h-6z']
    },
    {
      label: 'Productos',
      route: '/admin/productos',
      paths: ['M21 8l-9-5-9 5 9 5 9-5z', 'M3 8v8l9 5 9-5V8', 'M12 13v8']
    },
    {
      label: 'Ventas y caja',
      route: '/admin/ventas',
      paths: ['M6 3h12v18l-3-2-3 2-3-2-3 2z', 'M9 8h6', 'M9 12h6', 'M9 16h4']
    },
    {
      label: 'Stock',
      route: '/admin/stock',
      paths: ['M12 3l9 5-9 5-9-5 9-5z', 'M3 12l9 5 9-5', 'M3 16l9 5 9-5']
    },
    {
      label: 'Fiado',
      route: '/admin/fiado',
      paths: [
        'M17 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2',
        'M9.5 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8',
        'M22 21v-2a4 4 0 0 0-3-3.87'
      ]
    },
    {
      label: 'Proveedores y compras',
      route: '/admin/proveedores',
      paths: [
        'M1 5h12v11H1z',
        'M13 8h4l4 4v4h-8z',
        'M4.5 19a1.5 1.5 0 1 0 3 0 1.5 1.5 0 1 0-3 0',
        'M17.5 19a1.5 1.5 0 1 0 3 0 1.5 1.5 0 1 0-3 0'
      ]
    },
    // {
      // label: 'Facturación',
      // route: '/admin/facturacion',
      // paths: ['M6 2h9l5 5v15H6z', 'M14 2v6h6', 'M9 13h7', 'M9 17h5']
    // }
  ];

  constructor() {
    this.router.events
      .pipe(
        filter((evento): evento is NavigationEnd => evento instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe(() => this.actualizarEncabezado());
  }

  async ngOnInit(): Promise<void> {
    this.actualizarEncabezado();

    if (!(await this.authService.validarSesion())) {
      await this.router.navigate(['/login']);
    }
  }

  async logout(): Promise<void> {
    await this.authService.logout();
    await this.router.navigate(['/login']);
  }

  private actualizarEncabezado(): void {
    let ruta = this.router.routerState.snapshot.root;
    while (ruta.firstChild) {
      ruta = ruta.firstChild;
    }

    const titulo = ruta.data['title'];
    const kicker = ruta.data['kicker'];

    this.pageTitle.set(typeof titulo === 'string' ? titulo : 'Panel');
    this.pageKicker.set(typeof kicker === 'string' ? kicker : 'General');
  }
}
