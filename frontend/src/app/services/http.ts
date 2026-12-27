import { getAccessToken } from './token-manager';

export const BASE_URL: string = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5137/api';
const TIMEOUT = Number(import.meta.env.VITE_API_TIMEOUT) || 30_000;

/** The server answered and said no: repeating the same will not help. */
export class Rejected extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly type?: string,
  ) {
    super(message);
  }
}

/** No connection, server off or too busy: worth trying again. */
export class Unreachable extends Error {
  constructor(readonly retryAfterSeconds?: number) {
    super(retryAfterSeconds
      ? `Hay demasiadas solicitudes. Espere ${Math.ceil(retryAfterSeconds / 60) === 1 ? 'un minuto' : `${Math.ceil(retryAfterSeconds / 60)} minutos`} y vuelva a intentarlo.`
      : 'No hay conexión con el servidor.');
  }
}

export interface RequestOptions {
  method?: string;
  body?: unknown;
  headers?: Record<string, string>;
  auth?: boolean;
  timeout?: number;
}

const RETRY = new Set([408, 425, 429, 500, 502, 503, 504]);

const send = async (path: string, { method = 'GET', body, headers, auth, timeout = TIMEOUT }: RequestOptions) => {
  const token = auth ? getAccessToken() : null;
  const abort = new AbortController();
  const timer = setTimeout(() => abort.abort(), timeout);
  try {
    const response = await fetch(BASE_URL + path, {
      method,
      credentials: 'include',
      signal: abort.signal,
      headers: {
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...headers,
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    // The body is read inside the same time limit: the connection can also drop here.
    return { response, text: await response.text() };
  } catch {
    throw new Unreachable();
  } finally {
    clearTimeout(timer);
  }
};

const parse = (text: string) => {
  try {
    return text ? JSON.parse(text) : undefined;
  } catch {
    return undefined;
  }
};

const explain = (data: any, status: number): string => {
  const first = data?.errors?.[0]?.errors?.[0];
  if (first) return first;
  if (data?.message) return data.message;
  if (status === 401) return 'Su sesión terminó. Entre de nuevo.';
  if (status === 403) return 'Su cuenta no tiene permiso para esto.';
  if (status === 404) return 'No se encontró.';
  return 'El servidor no aceptó los datos.';
};

export const request = async <T = any>(path: string, options: RequestOptions = {}): Promise<T> => {
  // Just opened: the token is asked for once, instead of letting every request fail with a 401.
  if (options.auth && !getAccessToken()) await (await import('./session')).ensureToken();

  let { response, text } = await send(path, options);

  if (response.status === 401 && options.auth) {
    const { renewSession } = await import('./session');
    if (await renewSession()) ({ response, text } = await send(path, options));
  }

  const data = parse(text);
  if (response.ok) {
    // A proxy or a captive portal can answer 200 with a page that is not ours.
    if (text && data === undefined) throw new Unreachable();
    return data as T;
  }
  if (RETRY.has(response.status)) throw new Unreachable(Number(response.headers.get('Retry-After')) || undefined);
  throw new Rejected(explain(data, response.status), response.status, data?.type);
};
