import { environment } from '../../environments/environment';

interface DespensaRuntimeConfig {
  apiUrl?: string;
}

declare global {
  interface Window {
    __DESPENSA_CONFIG__?: DespensaRuntimeConfig;
  }
}

const runtimeApiUrl =
  typeof window !== 'undefined' ? window.__DESPENSA_CONFIG__?.apiUrl?.trim() : '';

// Permite sobrescribir la URL de la API en despliegue editando config.js sin recompilar.
export const API_URL = (runtimeApiUrl || environment.apiUrl).replace(/\/+$/, '');
