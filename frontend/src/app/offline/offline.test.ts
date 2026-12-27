import 'fake-indexeddb/auto';
import { beforeEach, describe, expect, it, vi } from 'vitest';

// The outbox against a server that fails in every way, without a browser.
const answer = vi.fn();
vi.mock('../services/captcha', () => ({ getCaptchaToken: async () => null }));

const storage = new Map<string, string>();
vi.stubGlobal('localStorage', {
  getItem: (k: string) => storage.get(k) ?? null, setItem: (k: string, v: string) => void storage.set(k, v), removeItem: (k: string) => void storage.delete(k),
});
vi.stubGlobal('fetch', (url: string, init: RequestInit) => answer(url, init));

const json = (status: number, body: unknown, headers = {}) => new Response(status === 204 ? null : JSON.stringify(body), { status, headers });
const created = () => json(201, { data: { notificationNumber: 'ABC-234' } });

const { busyUntil, discard, enqueue, flush } = await import('./outbox');
const db = await import('./db');
const { deleteDraft, loadDraft, saveDraft } = await import('./drafts');
const item = async (id: string) => db.get<any>('outbox', id);
const until = (check: () => Promise<boolean>) => vi.waitFor(async () => expect(await check()).toBe(true));

beforeEach(async () => {
  answer.mockReset();
  for (const key of await db.keys('outbox')) await discard(key);
});

describe('bandeja de salida', () => {
  it('borra los datos del teléfono solo cuando el servidor confirma', async () => {
    answer.mockRejectedValueOnce(new TypeError('red'));
    await enqueue({ id: 'a', kind: 'report', label: 'Reporte', body: { secreto: 1 }, draft: { secreto: 1 } });
    await until(async () => (await item('a')).attempts === 1);
    expect(await item('a')).toMatchObject({ state: 'pending', body: { secreto: 1 } });

    answer.mockImplementation(async () => created());
    await flush(true);
    const sent = await item('a');
    expect(sent).toMatchObject({ state: 'sent', code: 'ABC-234' });
    expect(sent.body).toBeUndefined();
    expect(sent.draft).toBeUndefined();
  });

  it('repite siempre con la misma clave', async () => {
    answer.mockResolvedValueOnce(json(503, {})).mockRejectedValueOnce(new TypeError('red')).mockImplementation(async () => created());
    await enqueue({ id: 'clave-1', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('clave-1')).attempts === 1);
    await flush(true);
    await flush(true);
    expect(answer.mock.calls.map(([, init]) => init.headers['Idempotency-Key'])).toEqual(['clave-1', 'clave-1', 'clave-1']);
    expect((await item('clave-1')).state).toBe('sent');
  });

  it('espera cada vez más, o lo que pida el servidor', async () => {
    answer.mockRejectedValue(new TypeError('red'));
    await enqueue({ id: 'b', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('b')).attempts === 1);
    const first = (await item('b')).nextAt - Date.now();
    await flush(true);
    const second = (await item('b')).nextAt - Date.now();
    expect(second).toBeGreaterThan(first);

    answer.mockResolvedValue(json(429, {}, { 'Retry-After': '600' }));
    await flush(true);
    expect((await item('b')).nextAt - Date.now()).toBeGreaterThan(590_000);
  });

  it('cuando el servidor pide esperar, nada lo apura: ni otro reporte, ni la conexión que vuelve', async () => {
    answer.mockResolvedValueOnce(json(429, {}, { 'Retry-After': '600' })).mockImplementation(async () => created());
    await enqueue({ id: 'g', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('g')).attempts === 1);
    await enqueue({ id: 'h', kind: 'report', label: 'Reporte', body: {} });
    await flush(true);
    await flush(true);
    expect(answer).toHaveBeenCalledTimes(1);
    expect(busyUntil()).toBeGreaterThan(Date.now() + 590_000);

    // Cuando pasa el tiempo, salen los dos solos y con su misma clave.
    vi.setSystemTime(Date.now() + 601_000);
    await flush();
    vi.useRealTimers();
    expect((await item('g')).state).toBe('sent');
    expect((await item('h')).state).toBe('sent');
    expect(answer.mock.calls.map(([, init]) => init.headers['Idempotency-Key'])).toEqual(['g', 'g', 'h']);
  });

  it('no se cree una espera absurda', async () => {
    answer.mockResolvedValue(json(503, {}, { 'Retry-After': '99999999' }));
    await enqueue({ id: 'i', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('i')).attempts === 1);
    expect((await item('i')).nextAt - Date.now()).toBeLessThanOrEqual(3_600_000);
  });

  it('distingue un rechazo, que se explica, de una página que no es la nuestra', async () => {
    answer.mockResolvedValue(json(400, { message: 'Revise el teléfono: solo números.' }));
    await enqueue({ id: 'c', kind: 'report', label: 'Reporte', body: { x: 1 }, draft: { x: 1 } });
    await until(async () => (await item('c')).state === 'rejected');
    expect(await item('c')).toMatchObject({ error: 'Revise el teléfono: solo números.', draft: { x: 1 } });

    answer.mockResolvedValue(new Response('<html>Portal de la wifi</html>', { status: 200 }));
    await enqueue({ id: 'd', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('d')).attempts === 1);
    expect((await item('d')).state).toBe('pending');
  });

  it('los datos añadidos esperan a que el reporte haya salido', async () => {
    answer.mockRejectedValueOnce(new TypeError('red'));
    await enqueue({ id: 'e', kind: 'report', label: 'Reporte', body: {} });
    await until(async () => (await item('e')).attempts === 1);
    await enqueue({ id: 'e2', kind: 'details', label: 'Más datos', key: 'e', after: 'e', body: {} });
    await flush();
    expect(answer).toHaveBeenCalledTimes(1);
    answer.mockImplementation(async (url: string) => (url.endsWith('complement') ? json(204, null) : created()));
    await flush(true);
    expect((await item('e2')).state).toBe('sent');
    expect(answer.mock.calls.at(-1)![1].headers['Idempotency-Key']).toBe('e');
  });

  it('no envía lo de un médico si no es quien tiene la sesión', async () => {
    await enqueue({ id: 'f', kind: 'review', label: 'Evaluación', owner: 'otro', body: {} });
    await flush(true);
    expect(answer).not.toHaveBeenCalled();
    expect((await item('f')).state).toBe('pending');
  });
});

describe('borradores', () => {
  it('recupera el último toque aunque la base no llegara a escribirse', async () => {
    await saveDraft('report:family', { n: 1 });
    storage.set('ultimo:report:family', JSON.stringify({ value: { n: 2 }, savedAt: Date.now() }));
    expect((await loadDraft<any>('report:family'))?.value.n).toBe(2);
    await deleteDraft('report:family');
    expect(await loadDraft('report:family')).toBeNull();
  });

  it('caducan a los siete días', async () => {
    await db.put('drafts', 'viejo', { value: 1, savedAt: Date.now() - 8 * 24 * 3600 * 1000 });
    expect(await loadDraft('viejo')).toBeNull();
    expect(await db.keys('drafts')).not.toContain('viejo');
  });
});
