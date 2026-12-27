/**
 * Local store (IndexedDB) for drafts, the outbox and copies of server data.
 * What is kept, for how long and why: docs/decisiones/0001-datos-en-el-telefono.md
 */
export type StoreName = 'drafts' | 'outbox' | 'cache';

const NAME = 'farmacovigilancia';
const STORES: StoreName[] = ['drafts', 'outbox', 'cache'];

let opening: Promise<IDBDatabase | null> | null = null;
// Some browsers forbid IndexedDB in private windows. The app still works, without surviving a reload.
const memory: Record<StoreName, Map<string, unknown>> = { drafts: new Map(), outbox: new Map(), cache: new Map() };

const open = () =>
  (opening ??= new Promise((resolve) => {
    try {
      const request = indexedDB.open(NAME, 1);
      request.onupgradeneeded = () => STORES.forEach((s) => request.result.createObjectStore(s));
      request.onsuccess = () => {
        request.result.onversionchange = () => request.result.close();
        resolve(request.result);
      };
      request.onerror = () => resolve(null);
    } catch {
      resolve(null);
    }
  }));

const run = async <T>(store: StoreName, mode: IDBTransactionMode, action: (s: IDBObjectStore) => IDBRequest<T>) => {
  const db = await open();
  if (!db) return undefined;
  return new Promise<T>((resolve, reject) => {
    const tx = db.transaction(store, mode, { durability: 'strict' });
    const request = action(tx.objectStore(store));
    // Only when the transaction ends is it really on disk.
    tx.oncomplete = () => resolve(request.result);
    tx.onerror = tx.onabort = () => reject(tx.error ?? new Error('IndexedDB'));
  });
};

/** False when what is written will be lost on closing (private window). */
export const canPersist = async () => (await open()) !== null;

export const get = async <T>(store: StoreName, key: string): Promise<T | undefined> =>
  (await canPersist()) ? run(store, 'readonly', (s) => s.get(key) as IDBRequest<T>) : (memory[store].get(key) as T);

export const put = async (store: StoreName, key: string, value: unknown): Promise<void> => {
  if (await canPersist()) await run(store, 'readwrite', (s) => s.put(value, key));
  else memory[store].set(key, value);
};

export const remove = async (store: StoreName, key: string): Promise<void> => {
  if (await canPersist()) await run(store, 'readwrite', (s) => s.delete(key));
  else memory[store].delete(key);
};

export const keys = async (store: StoreName): Promise<string[]> =>
  (await canPersist())
    ? ((await run(store, 'readonly', (s) => s.getAllKeys())) as string[])
    : [...memory[store].keys()];

export const all = async <T>(store: StoreName): Promise<T[]> =>
  (await canPersist()) ? ((await run(store, 'readonly', (s) => s.getAll())) as T[]) : ([...memory[store].values()] as T[]);

export const removeWhere = async (store: StoreName, prefix: string): Promise<void> => {
  for (const key of await keys(store)) if (key.startsWith(prefix)) await remove(store, key);
};
