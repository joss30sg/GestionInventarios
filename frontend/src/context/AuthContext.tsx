import { ReactNode, createContext, useCallback, useContext, useEffect, useState } from 'react';
import { API_CONFIG } from '../constants';
import { UserRole } from '../types';
import {
  SessionUser,
  clearLegacyStorage,
  onAccessTokenChange,
  refreshSession,
  setAccessToken,
  toSession,
} from '../services/session';

type User = SessionUser;

interface AuthContextType {
  token: string | null;
  user: User | null;
  /** true mientras se intenta recuperar la sesión al cargar la página */
  initializing: boolean;
  login: (username: string, password: string) => Promise<void>;
  /** Entra sin contraseña con el token de demostración (rol de solo consulta en la demo pública) */
  loginAsGuest: () => Promise<void>;
  register: (username: string, email: string, password: string, role?: UserRole) => Promise<void>;
  logout: () => Promise<void>;
  isAuthenticated: boolean;
  isAdmin: boolean;
  isEmployee: boolean;
}

// El token de acceso dura 15 minutos: se renueva antes de que venza
const REFRESH_INTERVAL_MS = 12 * 60 * 1000;

const AuthContext = createContext<AuthContextType | undefined>(undefined);

async function postAuth(path: string, body: unknown, failureMessage: string) {
  const response = await fetch(`${API_CONFIG.baseURL}/api/auth/${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(body),
  });

  let data;
  try {
    data = JSON.parse(await response.text());
  } catch {
    throw new Error('Error de conexión con el servidor');
  }

  if (!response.ok) {
    throw new Error(data.message || failureMessage);
  }
  return data;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(null);
  const [user, setUser] = useState<User | null>(null);
  const [initializing, setInitializing] = useState(true);

  // Cualquier renovación (incluida la del cliente HTTP ante un 401) actualiza el estado
  useEffect(() => onAccessTokenChange(newToken => {
    setToken(newToken);
    if (!newToken) setUser(null);
  }), []);

  // Al cargar la página se recupera la sesión desde la cookie httpOnly
  useEffect(() => {
    clearLegacyStorage();
    refreshSession()
      .then(session => {
        if (session) setUser(session.user);
      })
      .finally(() => setInitializing(false));
  }, []);

  useEffect(() => {
    if (!token) return;
    const timer = setInterval(() => {
      refreshSession().then(session => {
        if (session) setUser(session.user);
      });
    }, REFRESH_INTERVAL_MS);
    return () => clearInterval(timer);
  }, [token]);

  const startSession = (data: any, fallback: Partial<User>) => {
    const session = toSession(data, fallback);
    setUser(session.user);
    setAccessToken(session.token);
  };

  const login = async (username: string, password: string) => {
    const data = await postAuth('login', { username, password }, 'Login fallido');
    startSession(data, { username });
  };

  const loginAsGuest = async () => {
    const response = await fetch(`${API_CONFIG.baseURL}/api/auth/demo-token`);
    if (!response.ok) {
      throw new Error('El acceso de invitado no está disponible en este entorno');
    }
    const data = await response.json();
    startSession(data, { username: 'invitado', role: data.role || 'Employee' });
  };

  const register = async (username: string, email: string, password: string, role: UserRole = 'Employee') => {
    const data = await postAuth('register', { username, email, password, role }, 'Registro fallido');
    startSession(data, { username, email, role });
  };

  const logout = useCallback(async () => {
    try {
      await fetch(`${API_CONFIG.baseURL}/api/auth/logout`, { method: 'POST', credentials: 'include' });
    } catch {
      // Aunque falle la red, la sesión local se cierra igual
    }
    setAccessToken(null);
    setUser(null);
  }, []);

  const isAdmin = user?.role === 'Admin';
  const isEmployee = user?.role === 'Employee';

  return (
    <AuthContext.Provider
      value={{
        token,
        user,
        initializing,
        login,
        loginAsGuest,
        register,
        logout,
        isAuthenticated: !!token,
        isAdmin,
        isEmployee,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error('useAuth debe ser usado dentro de AuthProvider');
  }
  return context;
}
