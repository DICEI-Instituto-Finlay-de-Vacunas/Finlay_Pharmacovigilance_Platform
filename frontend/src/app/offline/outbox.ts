import { useSyncExternalStore } from 'react';
import { all, put, remove } from './db';
import { Rejected, Unreachable, request } from '../services/http';
import { ensureToken, rememberedUser } from '../services/session';
import { getCaptchaToken } from '../services/captcha';

export type OutboxKind = 'report' | 'details' | 'staff-report' | 'review';

export interface OutboxItem {
  /** Also the idempotency key: it was born with the draft, so a retry never repeats a report. */
  id: string;
  kind: OutboxKind;
  /** What the person sees in the list; never personal data of the patient. */
  label: string;
  body?: any;
  /** Key header when it is not the id (details of a report already sent). */
  key?: string;
  /** Do not send before this one. */
  after?: string;
  /** Staff member it belongs to. */
  owner?: string;
  /** What was written in the form, to correct it if the server says no. Deleted when sent. */
  draft?: unknown;
  /** Draft it returns to. */
  draftKey?: string;
  /** What the item is about (report id). */
  subject?: string;
  state: 'pending' | 'sent' | 'rejected';
  createdAt: number;
  sentAt?: number;
  attempts: number;
  nextAt: number;
  /** The server asked to wait until nextAt: it is respected even if the connection comes back. */
  busy?: boolean;
  code?: string;
  error?: string;
  status?: number;
}

const PATHS: Record<OutboxKind, { path: string; auth: boolean }> = {
  report: { path: '/Report/createPublic', auth: false },
  details: { path: '/Report/complement', auth: false },
  'staff-report': { path: '/Report/staff', auth: true },
  review: { path: '/MedicalReview', auth: true },
};

/** Seconds before each new attempt; the last one repeats. */
export const WAITS = [5, 15, 60, 300, 900, 1800];
/** A wrong answer of a proxy must not leave a report waiting for days. */
const LONGEST_WAIT = 3600;
const KEEP_SENT = 30 * 24 * 60 * 60 * 1000;

interface Snapshot {
  items: OutboxItem[];
  sending: string | null;
}
let snapshot: Snapshot = { items: [], sending: null };
const listeners = new Set<() => void>();

const publish = (change: Partial<Snapshot>) => {
  snapshot = { ...snapshot, ...change };
  listeners.forEach((l) => l());
};
const reload = async () => publish({ items: (await all<OutboxItem>('outbox')).sort((a, b) => a.createdAt - b.createdAt) });

const channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel('bandeja');
channel?.addEventListener('message', () => void reload());

const save = async (item: OutboxItem) => {
  await put('outbox', item.id, item);
  await reload();
  channel?.postMessage('cambio');
};

export const useOutbox = () =>
  useSyncExternalStore(
    (l) => {
      listeners.add(l);
      return () => listeners.delete(l);
    },
    () => snapshot,
  );

export const enqueue = async (item: Pick<OutboxItem, 'id' | 'kind' | 'label' | 'body'> & Partial<OutboxItem>) => {
  await save({ state: 'pending', createdAt: Date.now(), attempts: 0, nextAt: 0, ...item });
  void flush();
};

export const discard = async (id: string) => {
  await remove('outbox', id);
  await reload();
  channel?.postMessage('cambio');
};

export const pendingOf = (owner?: string) => snapshot.items.filter((i) => i.state !== 'sent' && i.owner === owner);

const deliver = async (item: OutboxItem) => {
  const { path, auth } = PATHS[item.kind];
  const body = item.kind === 'report' ? { ...item.body, token: await getCaptchaToken() } : item.body;
  return request<{ data?: { notificationNumber: string } }>(path, {
    method: 'POST',
    body,
    auth,
    headers: { 'Idempotency-Key': item.key ?? item.id },
  });
};

/** One item. Returns false if there is no point in going on with the rest now. */
const attempt = async (item: OutboxItem): Promise<boolean> => {
  publish({ sending: item.id });
  try {
    const answer = await deliver(item);
    // Confirmed by the server: only now is it "sent", and the data leaves this device.
    await save({ ...item, state: 'sent', sentAt: Date.now(), code: answer?.data?.notificationNumber, body: undefined, draft: undefined, error: undefined });
    return true;
  } catch (error) {
    if (error instanceof Rejected && error.status !== 401 && error.type !== 'CaptchaRejected') {
      await save({ ...item, state: 'rejected', error: error.message, status: error.status });
      return true;
    }
    const asked = error instanceof Unreachable ? error.retryAfterSeconds : undefined;
    const wait = asked ? Math.min(asked, LONGEST_WAIT) : WAITS[Math.min(item.attempts, WAITS.length - 1)];
    await save({ ...item, attempts: item.attempts + 1, nextAt: Date.now() + wait * 1000, busy: !!asked });
    return false;
  } finally {
    publish({ sending: null });
  }
};

let timer: ReturnType<typeof setTimeout> | undefined;
let running: Promise<void> | null = null;

/** Until when the server asked to wait. It asked this phone, not one report: nothing else is sent meanwhile. */
export const busyUntil = (items = snapshot.items): number =>
  Math.max(0, ...items.filter((i) => i.state === 'pending' && i.busy && i.nextAt > Date.now()).map((i) => i.nextAt));

const sendAll = async (now: boolean) => {
  await reload();
  if (busyUntil()) return;
  for (const { id } of snapshot.items) {
    const item = snapshot.items.find((i) => i.id === id); // it may have changed while sending another
    if (item?.state !== 'pending' || (!now && item.nextAt > Date.now())) continue;

    const previous = item.after && snapshot.items.find((i) => i.id === item.after);
    if (previous && previous.state !== 'sent') continue;

    if (PATHS[item.kind].auth && (item.owner !== rememberedUser()?.id || !(await ensureToken()))) continue;
    if (!(await attempt(item))) break;
  }
};

const schedule = () => {
  clearTimeout(timer);
  const next = busyUntil() || Math.min(...snapshot.items.filter((i) => i.state === 'pending').map((i) => i.nextAt));
  if (Number.isFinite(next)) timer = setTimeout(() => void flush(), Math.max(1000, next - Date.now()));
};

/** Sends what is pending. With `now`, without waiting for the next turn ("Enviar ahora"), unless the server asked to wait. */
export const flush = (now = false): Promise<void> => {
  if (running) return now ? running.then(() => flush(true)) : running;
  return (running = (async () => {
    try {
      // Two tabs open: only one sends. The key would avoid a duplicate anyway.
      if (navigator.locks) await navigator.locks.request('bandeja', () => sendAll(now));
      else await sendAll(now);
    } finally {
      running = null;
      schedule();
    }
  })());
};

/** Starts the outbox: on opening, when the connection returns and when coming back to the page. */
export const startOutbox = async () => {
  for (const item of await all<OutboxItem>('outbox'))
    if (item.state === 'sent' && Date.now() - (item.sentAt ?? 0) > KEEP_SENT) await remove('outbox', item.id);

  // Background sync is not in every browser, so nothing depends on it.
  window.addEventListener('online', () => void flush(true));
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') void flush();
  });
  await flush(true);
};
