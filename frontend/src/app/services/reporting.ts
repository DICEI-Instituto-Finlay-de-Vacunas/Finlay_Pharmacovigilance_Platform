import { request } from './http';
import { loadCopy, saveCopy } from '../offline/drafts';

export interface CatalogItem { id: string; name: string }

/** Catalogs for the short form. The last copy is used without a connection. */
const catalog = (path: string, copy: string) => async (): Promise<CatalogItem[]> => {
  try {
    const items = await request<CatalogItem[]>(path, { timeout: 15_000 });
    await saveCopy(copy, items);
    return items;
  } catch {
    return (await loadCopy<CatalogItem[]>(copy))?.value ?? [];
  }
};

export const getVaccines = catalog('/GetCatalog/vaccines/actives', 'public:vaccines');
export const getSymptoms = catalog('/GetCatalog/symptoms/actives', 'public:symptoms');

export interface PublicStatus {
  notificationNumber: string;
  status: string;
  receivedAt: string;
  assignedAt?: string;
  reviewedAt?: string;
}

export const getPublicStatus = (code: string) =>
  request<PublicStatus>(`/Report/get-report?notificationNumber=${encodeURIComponent(code)}`);
