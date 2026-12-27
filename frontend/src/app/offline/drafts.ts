import { get, keys, put, remove, removeWhere } from './db';

const DAY = 24 * 60 * 60 * 1000;
export const DRAFT_DAYS = 7;

interface Stored<T> {
  value: T;
  savedAt: number;
}

// IndexedDB writes a little later. If the phone is switched off right after the last tap, that tap
// would be lost, so it is first written in localStorage, which is immediate, and removed from there
// as soon as IndexedDB confirms.
const LAST = 'ultimo:';
const attempt = <T>(action: () => T): T | null => {
  try {
    return action();
  } catch {
    return null; // private window or no space left: IndexedDB is still there
  }
};
const lastWritten = <T>(id: string) => attempt(() => JSON.parse(localStorage.getItem(LAST + id) ?? 'null') as Stored<T> | null);

export const saveDraft = async <T>(id: string, value: T) => {
  const stored: Stored<T> = { value, savedAt: Date.now() };
  attempt(() => localStorage.setItem(LAST + id, JSON.stringify(stored)));
  await put('drafts', id, stored);
  if (lastWritten(id)?.savedAt === stored.savedAt) attempt(() => localStorage.removeItem(LAST + id));
};

export const loadDraft = async <T>(id: string): Promise<Stored<T> | null> => {
  const inDatabase = await get<Stored<T>>('drafts', id);
  const last = lastWritten<T>(id);
  const stored = last && last.savedAt >= (inDatabase?.savedAt ?? 0) ? last : inDatabase;
  if (!stored) return null;
  if (Date.now() - stored.savedAt > DRAFT_DAYS * DAY) {
    await deleteDraft(id);
    return null;
  }
  return stored;
};

export const deleteDraft = async (id: string) => {
  attempt(() => localStorage.removeItem(LAST + id));
  await remove('drafts', id);
};

export const deleteDraftsOf = async (prefix: string) => {
  attempt(() => Object.keys(localStorage).filter((k) => k.startsWith(LAST + prefix)).forEach((k) => localStorage.removeItem(k)));
  await removeWhere('drafts', prefix);
};

// ---- Copies of server data, to read without a connection ----

export const saveCopy = <T>(id: string, value: T) => put('cache', id, { value, savedAt: Date.now() } satisfies Stored<T>);

export const loadCopy = async <T>(id: string): Promise<Stored<T> | null> => {
  const stored = await get<Stored<T>>('cache', id);
  return stored && Date.now() - stored.savedAt <= DRAFT_DAYS * DAY ? stored : null;
};

/** Removes everything that is past its date. Called when the app opens. */
export const removeExpired = async () => {
  for (const key of attempt(() => Object.keys(localStorage)) ?? [])
    if (key.startsWith(LAST) && Date.now() - (lastWritten(key.slice(LAST.length))?.savedAt ?? 0) > DRAFT_DAYS * DAY) attempt(() => localStorage.removeItem(key));
  for (const store of ['drafts', 'cache'] as const)
    for (const key of await keys(store)) {
      const stored = await get<Stored<unknown>>(store, key);
      if (stored && Date.now() - stored.savedAt > DRAFT_DAYS * DAY) await remove(store, key);
    }
};

