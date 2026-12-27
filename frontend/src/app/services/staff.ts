import { Unreachable, request } from './http';
import { loadCopy, saveCopy } from '../offline/drafts';

export interface ReportListItem {
  id: string;
  notificationNumber: string;
  version: number;
  status: string;
  source: 'Web' | 'Paper' | 'Phone';
  receivedAt: string;
  patientName?: string;
  ageMonths?: number;
  gender: string;
  municipalityName?: string;
  provinceName?: string;
  vaccines: (string | null)[];
  events: (string | null)[];
  isUrgent: boolean;
  prefersCall: boolean;
  senderVerified: boolean;
  reviewerName?: string;
  assignedAt?: string;
  dueAt?: string;
  isLate: boolean;
}

export interface Paged<T> { items: T[]; totalCount: number; pageNumber: number; pageSize: number }

export interface ReportEvent {
  id: string; reportedAs?: string; isWarningSign: boolean; symptomId?: string; symptomName?: string; description?: string;
  startDate?: string; finishDate?: string; currentStatus: string; intensity: string; severityLevel: string;
  visitedDoctor?: boolean; wentToEmergencyRoom?: boolean; wasHospitalized?: boolean; permanentDisability?: boolean;
  anomaly?: boolean; resultedInDeath?: boolean; deathDate?: string;
  laboratoryResults?: string; medDRACode?: string; retClassification?: string;
}

export interface ReportVaccination {
  id: string; vaccineId?: string; vaccineName?: string; reportedVaccine?: string; administrationDate?: string;
  datePrecision: 'Exact' | 'Approximate' | 'NotReported'; lot?: string; doseNumber: string; site: string; center?: string;
}

export interface ReportDetail {
  id: string; notificationNumber: string; version: number; status: string; source: 'Web' | 'Paper' | 'Phone';
  reportDate: string; receivedAt: string; narrative?: string; prefersCall: boolean; senderVerified: boolean; isUrgent: boolean;
  subject: {
    fullName?: string; identityNumber?: string; ageMonths?: number; gender: string; isPregnant?: boolean; municipalityId?: number;
    municipalityName?: string; provinceName?: string; address?: string; phoneNumber?: string; email?: string;
    currentMedications?: string; allergies?: string; medicalHistory?: string;
  };
  reporter: { fullName?: string; relationship: string; phoneNumber?: string; email?: string; professionalLicense?: string; institution?: string };
  vaccinations: ReportVaccination[];
  events: ReportEvent[];
  contributions: { itemId?: string; field: string; value: string; origin: string; by?: string; at: string }[];
  assignment?: { reviewerId: string; reviewerName?: string; assignedAt: string; dueAt: string; isLate: boolean; status: string };
  review?: { causality: string; clinicalSignificance: string; reviewedAt: string };
}

/** Data and, if it comes from this device because there is no connection, when it was saved. */
export interface Fresh<T> { value: T; savedAt?: number }

/** Asks the server; without a connection, returns the last copy of this device. */
const withCopy = async <T>(copy: string, ask: () => Promise<T>): Promise<Fresh<T>> => {
  try {
    const value = await ask();
    await saveCopy(copy, value);
    return { value };
  } catch (error) {
    const stored = error instanceof Unreachable ? await loadCopy<T>(copy) : null;
    if (!stored) throw error;
    return stored;
  }
};

const query = (params: Record<string, unknown>) =>
  new URLSearchParams(Object.entries(params).filter(([, v]) => v !== '' && v !== undefined && v !== false).map(([k, v]) => [k, String(v)])).toString();

export interface ListParams { state?: string; search?: string; urgent?: boolean; pageNumber: number; pageSize: number }

export const getMyReports = (userId: string, params: ListParams) =>
  withCopy(`user:${userId}:list:${query({ ...params })}`, () => request<Paged<ReportListItem>>(`/Report/reviewer?${query({ ...params })}`, { auth: true }));

export const getMyReport = (userId: string, id: string) =>
  withCopy(`user:${userId}:report:${id}`, () => request<ReportDetail>(`/Report/reviewer/${id}`, { auth: true }));

/** Saves the open reports of the list, so that they can be read and assessed without a connection. */
export const keepForLater = async (userId: string, items: ReportListItem[]) => {
  for (const item of items) {
    const copy = await loadCopy<ReportDetail>(`user:${userId}:report:${item.id}`);
    if (copy?.value.version === item.version) continue;
    try {
      await getMyReport(userId, item.id);
    } catch {
      return; // the connection is gone; the next visit goes on
    }
  }
};

export const getMunicipalReports = (params: ListParams) => request<Paged<ReportListItem>>(`/Report/municipal?${query({ ...params })}`, { auth: true });
export const getMunicipalReport = (id: string) => request<ReportDetail>(`/Report/municipal/${id}`, { auth: true });
export const getReviewers = () => request<{ id: string; fullName: string; institution: string }[]>('/MedicalReviewer/summary', { auth: true });
export const assign = (aefiReportId: string, medicalReviewerId: string, replace: boolean) =>
  request(`/MedicalReviewAssignment/${replace ? 'reassigned' : 'create'}`, { method: 'POST', auth: true, body: { aefiReportId, medicalReviewerId } });

export interface DuplicateSide {
  id: string;
  notificationNumber: string; reportDate: string; vaccinatedSubject: { fullName?: string; age?: number }; status: string;
  vaccinations: { vaccineName?: string }[]; adverseEvents: { startDate?: string }[];
}
export const getDuplicates = () =>
  request<Paged<{ id: string; subjectName?: string; originalReportDate: string; copyReportDate: string }>>('/ReportDuplicate/pending?pageNumber=1&pageSize=100', { auth: true });
export const getDuplicate = (id: string) => request<{ aefiReportOriginal: DuplicateSide; aefiReportCopy: DuplicateSide }>(`/ReportDuplicate/${id}`, { auth: true });
export const resolveDuplicate = (id: string, verdict: 'ConfirmedDuplicate' | 'SeparateAsNew') =>
  request(`/ReportDuplicate/${id}/resolve`, { method: 'POST', auth: true, body: { verdict } });

export const getUnassigned = (pageNumber: number) => request<Paged<ReportListItem>>(`/Report/unassigned?pageNumber=${pageNumber}&pageSize=20`, { auth: true });
export const getHeads = () =>
  request<Paged<{ id: string; userName: string; provinceId: number; municipalityId: number }>>('/SectionResponsible/GetAll?pageNumber=1&pageSize=500', { auth: true });
export const routeReport = (reportId: string, sectionResponsibleId: string) =>
  request(`/Report/${reportId}/route`, { method: 'POST', auth: true, body: { sectionResponsibleId } });
