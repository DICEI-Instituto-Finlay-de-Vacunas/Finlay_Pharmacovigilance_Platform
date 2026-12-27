import { describe, expect, it } from 'vitest';
import { dayBefore, formatDate, formatDateTime } from './cuba-time';

describe('fechas', () => {
  it('muestra la hora de Cuba que envía el servidor, sin moverla', () => {
    expect(formatDateTime('2027-01-08T17:43:14.123')).toBe('8 ene 2027, 17:43');
    expect(formatDateTime('2027-07-08T00:05:00')).toBe('8 jul 2027, 0:05'.replace('0:05', '00:05'));
    expect(formatDate('2027-01-08T23:59:59')).toBe('8 ene 2027');
  });
  it('sin dato no inventa nada', () => {
    expect(formatDate(null)).toBe('');
    expect(formatDate('')).toBe('');
  });
  it('ayer es el día anterior en el calendario del teléfono', () => {
    expect(dayBefore(1, new Date(2027, 0, 1, 0, 30))).toBe('2026-12-31');
    expect(dayBefore(0, new Date(2027, 2, 14, 23, 59))).toBe('2027-03-14');
  });
});
