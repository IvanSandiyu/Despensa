import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  usuario = '';
  password = '';
  loading = false;
  error = '';

  async onSubmit(): Promise<void> {
    this.error = '';
    this.loading = true;

    try {
      await this.authService.login(this.usuario, this.password);
      await this.router.navigate(['/admin']);
    } catch (err) {
      this.error = err instanceof Error ? err.message : 'No se pudo iniciar sesión.';
    } finally {
      this.loading = false;
    }
  }
}
