import { API_CONFIG, AUTH_STORAGE_KEYS } from '../constants';
import { UserRole } from '../types';

// El token de acceso vive solo en memoria: un script inyectado (XSS) no puede leerlo de localStorage.
// La sesión se recupera con el token de refresco, que el backend guarda en una cookie httpOnly.

export interface SessionUser {
  id?: number;
  username: string;
  email?: string;
  role?: UserRole;
}

export interface Session {
  token: string;
  user: SessionUser;
}

type Listener = (token: string | null) => void;

let accessToken: string | null = null;
const listeners = new Set<Listener>();
let refreshInFlight: Promise<Session | null> | null = null;

export const getAccessToken = () => accessToken;

export function setAccessToken(token: string | null) {
  accessToken = token;
  listeners.forEach(listener => listener(token));
}

export function onAccessTokenChange(listener: Listener) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function toSession(data: any, fallback: Partial<SessionUser> = {}): Session {
  return {
    token: data.token,
    user: {
      id: data.user?.id,
      username: data.user?.username || fallback.username || '',
      email: data.user?.email || fallback.email,
      role: data.user?.role || fallback.role || 'Employee',
    },
  };
}

/**
 * Pide un token de acceso nuevo usando la cookie de refresco.
 * Si varias peticiones lo necesitan a la vez, comparten una sola llamada.
 */
export function refreshSession(): Promise<Session | null> {
  if (!refreshInFlight) {
    refreshInFlight = fetch(`${API_CONFIG.baseURL}/api/auth/refresh`, {
      method: 'POST',
      credentials: 'include',
    })
      .then(async response => {
        if (!response.ok) {
          setAccessToken(null);
          return null;
        }
        const session = toSession(await response.json());
        setAccessToken(session.token);
        return session;
      })
      .catch(() => {
        setAccessToken(null);
        return null;
      })
      .finally(() => {
        refreshInFlight = null;
      });
  }
  return refreshInFlight;
}

/** Borra los datos de sesión que versiones anteriores guardaban en localStorage */
export function clearLegacyStorage() {
  localStorage.removeItem(AUTH_STORAGE_KEYS.TOKEN);
  localStorage.removeItem(AUTH_STORAGE_KEYS.USER);
}
