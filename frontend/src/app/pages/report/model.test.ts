import { describe, expect, it } from 'vitest';
import { ageMonths, check, newDraft, toBody } from './model';

const complete = () => {
  const d = newDraft();
  return { ...d, signs: ['fever'], eventIds: { fever: 'e1' }, vaccines: [{ ...d.vaccines[0], choice: 'unknown', when: 'unknown' as const }], name: 'P. F.', age: '8', ageUnit: 'months' as const, sex: 'Male', phone: '50000000' };
};

describe('el reporte corto', () => {
  it('pide como mucho siete respuestas', () => {
    const d = newDraft();
    const asked = [1, 2, 3].flatMap((screen) => Object.keys(check(d, screen)));
    expect(asked).toHaveLength(7);
    expect([1, 2, 3].flatMap((screen) => Object.keys(check(complete(), screen)))).toEqual([]);
  });

  it('solo envía lo que se respondió', () => {
    const body = JSON.parse(JSON.stringify(toBody(complete(), 'family')));
    expect(body.vaccinatedSubject).toEqual({ fullName: 'P. F.', ageMonths: 8, gender: 'Male' });
    expect(body.reporter).toEqual({ phoneNumber: '50000000' });
    expect(body.vaccinations).toEqual([{ id: expect.any(String), reportedVaccine: 'No sabe cuál', datePrecision: 'NotReported' }]);
    expect(body.adverseEvents).toEqual([{ id: 'e1', reportedAs: 'Fiebre', isWarningSign: false }]);
    expect(body.narrative).toBeUndefined();
  });

  it('«hace unos días» no se convierte en una fecha', () => {
    const d = complete();
    d.vaccines[0] = { ...d.vaccines[0], when: 'days' as never };
    expect(toBody(d, 'family').vaccinations[0]).toMatchObject({ administrationDate: undefined, datePrecision: 'Approximate' });
  });

  it('«ayer» se cuenta desde el día en que se escribió, aunque se envíe después', () => {
    const d = { ...complete(), startedAt: new Date(2027, 0, 5, 3, 10).toISOString() };
    d.vaccines[0] = { ...d.vaccines[0], when: 'yesterday' as never };
    expect(toBody(d, 'family').vaccinations[0].administrationDate).toBe('2027-01-04');
  });

  it('quien prefiere que le llamen solo da un nombre y un teléfono', () => {
    const d = { ...newDraft(), prefersCall: true, name: 'P. F.', phone: '50000000' };
    expect([1, 2, 3].flatMap((screen) => Object.keys(check(d, screen)))).toEqual([]);
    expect(check({ ...d, phone: '', email: 'a@ejemplo.test' }, 3).contact).toBeTruthy();
  });

  it('entiende la edad en años, meses y medios años', () => {
    expect(ageMonths({ age: '2', ageUnit: 'years' })).toBe(24);
    expect(ageMonths({ age: '1,5', ageUnit: 'years' })).toBe(18);
    expect(ageMonths({ age: '8', ageUnit: 'months' })).toBe(8);
    expect(ageMonths({ age: 'dos', ageUnit: 'years' })).toBeNull();
    expect(ageMonths({ age: '900', ageUnit: 'years' })).toBeNull();
  });
});
