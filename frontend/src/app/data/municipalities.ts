import data from './municipalities.json';

// Same ids as the database (a server test compares both).
interface Province {
  id: number;
  name: string;
  municipalities: [number, string][];
}

export const PROVINCES_DATA = data as unknown as Province[];
export const PROVINCES = PROVINCES_DATA.map((p) => p.name);

const province = (name: string) => PROVINCES_DATA.find((p) => p.name === name);

export const getProvinces = (): string[] => [...PROVINCES].sort((a, b) => a.localeCompare(b, 'es'));

export const getMunicipalitiesByProvince = (name: string): string[] =>
  province(name)?.municipalities.map(([, m]) => m) ?? [];

export const getProvinceId = (name: string): number => province(name)?.id ?? 0;

export const getMunicipalityId = (provinceName: string, municipalityName: string): number =>
  province(provinceName)?.municipalities.find(([, m]) => m === municipalityName)?.[0] ?? 0;

export const getProvinceNameById = (id: number): string => PROVINCES_DATA.find((p) => p.id === id)?.name ?? '';

export const getMunicipalityNameById = (provinceId: number, municipalityId: number): string =>
  PROVINCES_DATA.find((p) => p.id === provinceId)?.municipalities.find(([id]) => id === municipalityId)?.[1] ?? '';
