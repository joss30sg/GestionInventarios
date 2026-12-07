import { afterEach, beforeEach, describe, it, expect, vi } from 'vitest';
import { clearLegacyStorage, getAccessToken, onAccessTokenChange, refreshSession, setAccessToken } from './session';

describe('sesión en memoria', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock);
    fetchMock.mockReset();
    setAccessToken(null);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('renueva la sesión con la cookie y guarda el token solo en memoria', async () => {
    fetchMock.mockResolvedValue({
      ok: true,
      json: async () => ({ token: 'nuevo-token', user: { id: 1, username: 'admin', role: 'Admin' } }),
    });

    const session = await refreshSession();

    expect(fetchMock).toHaveBeenCalledWith(expect.stringContaining('/api/auth/refresh'), expect.objectContaining({ method: 'POST', credentials: 'include' }));
    expect(session?.user.username).toBe('admin');
    expect(getAccessToken()).toBe('nuevo-token');
    expect(localStorage.getItem('auth_token')).toBeNull();
  });

  it('si varias peticiones necesitan renovar a la vez, hace una sola llamada', async () => {
    fetchMock.mockResolvedValue({ ok: true, json: async () => ({ token: 't', user: { username: 'admin' } }) });

    await Promise.all([refreshSession(), refreshSession(), refreshSession()]);

    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('si la cookie no es válida, deja la sesión cerrada y avisa a los suscriptores', async () => {
    setAccessToken('viejo');
    const listener = vi.fn();
    const unsubscribe = onAccessTokenChange(listener);
    fetchMock.mockResolvedValue({ ok: false });

    expect(await refreshSession()).toBeNull();
    expect(getAccessToken()).toBeNull();
    expect(listener).toHaveBeenLastCalledWith(null);
    unsubscribe();
  });

  it('borra el token que versiones anteriores guardaban en localStorage', () => {
    localStorage.setItem('auth_token', 'antiguo');
    localStorage.setItem('auth_user', '{}');

    clearLegacyStorage();

    expect(localStorage.getItem('auth_token')).toBeNull();
    expect(localStorage.getItem('auth_user')).toBeNull();
  });
});
