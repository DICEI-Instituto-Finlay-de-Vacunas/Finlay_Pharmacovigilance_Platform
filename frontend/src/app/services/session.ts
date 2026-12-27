import { BASE_URL, Rejected, Unreachable, request } from './http';
import { get, put, remove } from '../offline/db';
import { clearCopiesOfOthers } from '../offline/device-data';
import { clearAccessToken, getAccessToken, setAccessToken } from './token-manager';

export interface User {
  id: string;
  name: string;
  role: 'Admin' | 'MedicalReviewer' | 'SectionResponsible';
}

const KEY = 'sesion';
const MAX_AGE = 7 * 24 * 60 * 60 * 1000; // as long as the session of the server

/** Who was working on this device. Neither the password nor the token: only name and role. */
export const rememberedUser = (): User | null => {
  try {
    const { user, at } = JSON.parse(localStorage.getItem(KEY) ?? 'null') ?? {};
    return user && Date.now() - at < MAX_AGE ? user : null;
  } catch {
    return null;
  }
};

const remember = (user: User) => {
  try {
    localStorage.setItem(KEY, JSON.stringify({ user, at: Date.now() }));
  } catch {
    /* private window */
  }
};

export const forgetUser = () => {
  clearAccessToken();
  try {
    localStorage.removeItem(KEY);
  } catch {
    /* private window */
  }
};

const readToken = (token: string): User | null => {
  try {
    const json = decodeURIComponent(
      [...atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/'))]
        .map((c) => `%${c.charCodeAt(0).toString(16).padStart(2, '0')}`)
        .join(''),
    );
    const p = JSON.parse(json);
    return { id: p.sub, name: p.given_name, role: p['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] };
  } catch {
    return null;
  }
};

const accept = (token: string) => {
  setAccessToken(token);
  const user = readToken(token);
  if (user) remember(user);
  return user;
};

let onEnd: (() => void) | null = null;
export const onSessionEnd = (callback: () => void) => {
  onEnd = callback;
};

let renewing: Promise<User | null> | null = null;

/**
 * Asks for a new access token. Returns null if the server says that the session is over, and throws
 * Unreachable if it could not be asked: being offline does not close anybody's session.
 */
export const askForSession = () =>
  (renewing ??= (async () => {
    try {
      const data = await request<{ accessToken?: string }>('/Authentication/refresh', { method: 'POST', timeout: 20_000 });
      if (data?.accessToken) return accept(data.accessToken);
      forgetUser();
      return null;
    } catch (error) {
      if (error instanceof Unreachable) throw error;
      forgetUser();
      return null;
    } finally {
      renewing = null;
    }
  })());

/** Used after a 401: true if the request is worth repeating. */
export const renewSession = async (): Promise<boolean> => {
  const user = await askForSession();
  if (!user) onEnd?.();
  return user !== null;
};

/** Gets a token if there is none and somebody was working here. */
export const ensureToken = async (): Promise<boolean> => {
  if (getAccessToken()) return true;
  if (!rememberedUser()) return false;
  try {
    return (await askForSession()) !== null;
  } catch {
    return false;
  }
};

export const signIn = async (email: string, password: string, token?: string | null): Promise<User> => {
  const data = await request<{ accessToken: string }>('/Authentication/login', {
    method: 'POST',
    body: { email, password, token },
  });
  const user = accept(data.accessToken);
  if (!user) throw new Rejected('No se pudo iniciar la sesión.', 500);
  await remove('cache', PENDING);
  await clearCopiesOfOthers(user.id);
  return user;
};

// Without a connection the session stays open on the server, and its cookie in this browser. On a
// shared computer that is a risk, so it is noted down and closed as soon as there is a connection.
const PENDING = 'public:salida-pendiente';

export const signOut = async () => {
  forgetUser();
  await put('cache', PENDING, { value: true, savedAt: Date.now() });
  await finishSignOut();
};

/** Closes on the server a session that was left without a connection. */
export const finishSignOut = async () => {
  if (rememberedUser() || !(await get('cache', PENDING))) return;
  // keepalive: it is sent even if the page closes.
  const answer = await fetch(`${BASE_URL}/Authentication/logout`, { method: 'POST', credentials: 'include', keepalive: true }).catch(() => null);
  if (answer?.ok) await remove('cache', PENDING);
};
