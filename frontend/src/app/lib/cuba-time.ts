/**
 * The only place of the web app that formats dates.
 *
 * The server stores and sends Cuban local time ("2027-01-08T17:43:14", without offset), so it is
 * shown as it comes: no phone has to know the offset of Cuba, which can change by national decision.
 * "Today" is the date of the phone, the one the person is looking at.
 */
const pad = (n: number) => String(n).padStart(2, '0');

/** Server date ("...T17:43") read as it is written, whatever the time zone of the device. */
const parts = (value: string) => {
  const m = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2}))?/.exec(value);
  return m ? { y: +m[1], mo: +m[2], d: +m[3], h: m[4], mi: m[5] } : null;
};

const MONTHS = ['ene', 'feb', 'mar', 'abr', 'may', 'jun', 'jul', 'ago', 'sep', 'oct', 'nov', 'dic'];

export const formatDate = (value?: string | null): string => {
  const p = value ? parts(value) : null;
  return p ? `${p.d} ${MONTHS[p.mo - 1]} ${p.y}` : '';
};

export const formatDateTime = (value?: string | null): string => {
  const p = value ? parts(value) : null;
  return p ? `${formatDate(value)}${p.h ? `, ${p.h}:${p.mi}` : ''}` : '';
};

/** "2027-01-08" in the calendar of the phone, some days ago. */
export const dayBefore = (days: number, now = new Date()): string => {
  const d = new Date(now.getFullYear(), now.getMonth(), now.getDate() - days);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
};

export const formatTime = (ms: number): string => `${pad(new Date(ms).getHours())}:${pad(new Date(ms).getMinutes())}`;

/** A moment of this device, for messages such as "Datos de las 17:43". */
export const formatMoment = (ms: number): string => {
  const d = new Date(ms);
  return `${d.getDate()} ${MONTHS[d.getMonth()]}, ${formatTime(ms)}`;
};
