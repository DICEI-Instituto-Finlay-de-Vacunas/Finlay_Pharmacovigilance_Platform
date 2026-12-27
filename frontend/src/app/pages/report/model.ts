import { dayBefore } from '../../lib/cuba-time';

/** Who fills in the form: a family, a health professional without account, or a reviewer copying a paper or a call. */
export type Mode = 'family' | 'professional' | 'staff';

export type When = 'today' | 'yesterday' | 'days' | 'date' | 'unknown';

export interface VaccineAnswer {
  id: string;
  /** Catalog id, "unknown" (I don't know which) or "other" (written by hand). */
  choice: string;
  name: string;
  when: When | '';
  date: string;
}

export interface ReportDraft {
  /** Idempotency key: born here and kept until the server confirms. */
  id: string;
  startedAt: string;
  screen: number;
  signs: string[];
  /** Ids of the events, so that details can be added later even without a connection. */
  eventIds: Record<string, string>;
  narrative: string;
  prefersCall: boolean;
  vaccines: VaccineAnswer[];
  name: string;
  age: string;
  ageUnit: 'years' | 'months';
  sex: string;
  phone: string;
  email: string;
  municipalityId: string;
  professional: { name: string; license: string; institution: string };
  source: 'Paper' | 'Phone';
}

// PENDIENTE DE VALIDAR por los médicos del Instituto: qué señales son de alarma y sus palabras.
export const WARNING_SIGNS = [
  { key: 'breath', label: 'Le cuesta respirar', term: 'Dificultad para respirar' },
  { key: 'seizure', label: 'Convulsión', term: 'Convulsión' },
  { key: 'faint', label: 'Se desmayó', term: 'Desmayo' },
  { key: 'face', label: 'Se le hinchó la cara', term: 'Hinchazón de la cara' },
];

export const COMMON_SIGNS = [
  { key: 'fever', label: 'Fiebre', term: 'Fiebre' },
  { key: 'pain', label: 'Dolor donde lo pincharon', term: 'Dolor en el lugar de la inyección' },
  { key: 'swelling', label: 'Hinchado o rojo donde lo pincharon', term: 'Hinchazón en el lugar de la inyección' },
  { key: 'rash', label: 'Ronchas o picazón', term: 'Ronchas o picazón' },
  { key: 'vomit', label: 'Vómitos', term: 'Vómitos' },
  { key: 'diarrhea', label: 'Diarrea', term: 'Diarrea' },
  { key: 'crying', label: 'Llanto que no para', term: 'Llanto que no para' },
  { key: 'tired', label: 'Decaído o con mucho sueño', term: 'Decaimiento o sueño' },
  { key: 'headache', label: 'Dolor de cabeza', term: 'Dolor de cabeza' },
];

const SIGNS = [...WARNING_SIGNS, ...COMMON_SIGNS];
export const isWarning = (key: string) => WARNING_SIGNS.some((s) => s.key === key);
export const hasWarning = (d: ReportDraft) => d.signs.some(isWarning);

export const emptyVaccine = (): VaccineAnswer => ({ id: crypto.randomUUID(), choice: '', name: '', when: '', date: '' });

export const newDraft = (): ReportDraft => ({
  id: crypto.randomUUID(),
  startedAt: new Date().toISOString(),
  screen: 1,
  signs: [],
  eventIds: {},
  narrative: '',
  prefersCall: false,
  vaccines: [emptyVaccine()],
  name: '',
  age: '',
  ageUnit: 'years',
  sex: '',
  phone: '',
  email: '',
  municipalityId: '',
  professional: { name: '', license: '', institution: '' },
  source: 'Paper',
});

export const isEmpty = (d: ReportDraft) =>
  !d.signs.length && !d.narrative && !d.prefersCall && !d.name && !d.phone && !d.email && !d.age && !d.sex && !d.vaccines.some((v) => v.choice || v.when);

export type Errors = Record<string, string>;

const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const PHONE = /^[0-9+()\-\s.]{5,20}$/;

/** What is missing on a screen. "I don't know" and "call me" are always enough. */
export const check = (d: ReportDraft, screen: number, today = dayBefore(0)): Errors => {
  const e: Errors = {};
  if (screen === 1 && !d.prefersCall && !d.signs.length && !d.narrative.trim())
    e.signs = 'Marque lo que le pasa o cuéntelo con sus palabras.';

  if (screen === 2 && !d.prefersCall)
    d.vaccines.forEach((v) => {
      if (!v.choice) e[`vaccine-${v.id}`] = 'Elija una vacuna. Si no sabe cuál, marque «No sé cuál».';
      if (!v.when) e[`when-${v.id}`] = 'Diga cuándo fue, aunque sea más o menos.';
      if (v.when === 'date' && !v.date) e[`date-${v.id}`] = 'Ponga la fecha o elija otra respuesta.';
      if (v.when === 'date' && v.date > today) e[`date-${v.id}`] = 'Esa fecha todavía no ha llegado.';
    });

  if (screen === 3) {
    if (!d.name.trim()) e.name = 'Ponga un nombre o unas iniciales.';
    if (!d.prefersCall) {
      if (!d.age.trim()) e.age = 'Ponga la edad, aunque sea aproximada.';
      if (!d.sex) e.sex = 'Marque una opción.';
    }
    if (d.age.trim() && ageMonths(d) === null) e.age = 'Revise la edad: solo números.';
    if (!d.phone.trim() && !d.email.trim()) e.contact = 'Ponga un teléfono o un correo, el que prefiera.';
    if (d.prefersCall && !d.phone.trim()) e.contact = 'Para llamarle necesitamos un teléfono.';
    if (d.phone.trim() && !PHONE.test(d.phone.trim())) e.contact = 'Revise el teléfono: solo números.';
    if (d.email.trim() && !EMAIL.test(d.email.trim())) e.email = 'Revise el correo: le falta algo.';
  }
  return e;
};

export const ageMonths = (d: Pick<ReportDraft, 'age' | 'ageUnit'>): number | null => {
  const text = d.age.trim().replace(',', '.');
  if (!/^\d{1,3}(\.\d)?$/.test(text)) return null;
  const months = Math.round(Number(text) * (d.ageUnit === 'years' ? 12 : 1));
  return months <= 1440 ? months : null;
};

const vaccineBody = (v: VaccineAnswer, startedAt: Date) => ({
  id: v.id,
  vaccineId: v.choice === 'unknown' || v.choice === 'other' || !v.choice ? undefined : v.choice,
  reportedVaccine: v.choice === 'unknown' ? 'No sabe cuál' : v.name.trim() || undefined,
  administrationDate:
    v.when === 'today' ? dayBefore(0, startedAt) : v.when === 'yesterday' ? dayBefore(1, startedAt) : v.when === 'date' ? v.date : undefined,
  // "Hace unos días" is not a date, so none is sent: only that it is approximate.
  datePrecision: v.when === 'days' ? 'Approximate' : v.when && v.when !== 'unknown' ? 'Exact' : 'NotReported',
});

/** What is sent. A field without an answer is not sent: nothing is made up to fill a gap. */
export const toBody = (d: ReportDraft, mode: Mode) => {
  const startedAt = new Date(d.startedAt);
  const events = d.signs.map((key) => ({
    id: d.eventIds[key],
    reportedAs: SIGNS.find((s) => s.key === key)!.term,
    isWarningSign: isWarning(key),
  }));
  if (!events.length)
    events.push({ id: d.eventIds.other, reportedAs: d.narrative.trim() ? 'Contado con sus palabras' : 'Prefiere contarlo por teléfono', isWarningSign: false });

  return {
    reportDate: d.startedAt,
    narrative: d.narrative.trim() || undefined,
    prefersCall: d.prefersCall,
    vaccinatedSubject: {
      fullName: d.name.trim() || undefined,
      ageMonths: ageMonths(d) ?? undefined,
      gender: d.sex || undefined,
      municipalityId: d.municipalityId ? Number(d.municipalityId) : undefined,
    },
    vaccinations: d.vaccines.filter((v) => v.choice || v.when).map((v) => vaccineBody(v, startedAt)),
    adverseEvents: events,
    reporter: {
      phoneNumber: d.phone.trim() || undefined,
      email: d.email.trim() || undefined,
      ...(mode === 'professional' && {
        reporterRelationship: 'Doctor',
        fullName: d.professional.name.trim() || undefined,
        professionalLicense: d.professional.license.trim() || undefined,
        institution: d.professional.institution.trim() || undefined,
      }),
    },
    ...(mode === 'staff' && { source: d.source }),
  };
};
