import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button, Choices, FieldError, Notice, Page, SelectField, TextArea, TextField } from '../../ui/kit';
import { PROVINCES_DATA } from '../../data/municipalities';
import { DRAFT_DAYS, saveDraft } from '../../offline/drafts';
import { enqueue } from '../../offline/outbox';
import { getVaccines, type CatalogItem } from '../../services/reporting';
import { dayBefore, formatMoment } from '../../lib/cuba-time';
import {
  COMMON_SIGNS, WARNING_SIGNS, check, emptyVaccine, hasWarning, toBody,
  type Errors, type Mode, type ReportDraft, type VaccineAnswer, type When,
} from './model';

const TITLES = ['¿Qué le pasa?', '¿Qué vacuna le pusieron?', '¿A quién le pasó?'];

export const draftKey = (mode: Mode, owner?: string) => (mode === 'staff' ? `staff:${owner}` : `report:${mode}`);

export function ReportForm({ mode, owner, initial, onSent }: { mode: Mode; owner?: string; initial: ReportDraft; onSent: (d: ReportDraft) => void }) {
  const [draft, setDraft] = useState(initial);
  const [errors, setErrors] = useState<Errors>({});
  const [vaccines, setVaccines] = useState<CatalogItem[]>([]);
  const [trap, setTrap] = useState('');
  const [sending, setSending] = useState(false);
  const heading = useRef<HTMLHeadingElement>(null);
  const alarm = useRef<HTMLDivElement>(null);
  const form = useRef<HTMLFormElement>(null);
  const finished = useRef(false);
  const key = draftKey(mode, owner);

  useEffect(() => void getVaccines().then(setVaccines), []);

  // Every change is written down at once: there is no "save" button and nothing expires with the screen on.
  const change = (patch: Partial<ReportDraft>) =>
    setDraft((d) => {
      const next = { ...d, ...patch };
      if (!finished.current) void saveDraft(key, next);
      return next;
    });

  const go = (screen: number) => {
    setErrors({});
    change({ screen });
    window.scrollTo(0, 0);
    requestAnimationFrame(() => heading.current?.focus());
  };

  const next = async () => {
    const found = check(draft, draft.screen);
    setErrors(found);
    if (Object.keys(found).length) {
      requestAnimationFrame(() => {
        const first = form.current?.querySelector('[data-error]');
        first?.scrollIntoView({ block: 'center' });
        const area = first?.closest('fieldset, div');
        (area?.querySelector('input, textarea, select') as HTMLElement | null)?.focus({ preventScroll: true });
      });
      return;
    }
    if (draft.screen < 3) return go(draft.screen + 1);

    setSending(true);
    finished.current = true;
    await enqueue({
      id: draft.id,
      kind: mode === 'staff' ? 'staff-report' : 'report',
      owner,
      label: 'Reporte',
      draft,
      draftKey: key,
      body: { ...toBody(draft, mode), website: trap || undefined },
    });
    // From here on it is in the outbox; the draft stays only until the server says yes (see result.tsx).
    onSent(draft);
  };

  const toggle = (sign: string) => {
    const on = draft.signs.includes(sign);
    change({
      signs: on ? draft.signs.filter((s) => s !== sign) : [...draft.signs, sign],
      eventIds: { ...draft.eventIds, [sign]: draft.eventIds[sign] ?? crypto.randomUUID() },
      prefersCall: false,
    });
    if (!on && WARNING_SIGNS.some((s) => s.key === sign)) requestAnimationFrame(() => alarm.current?.scrollIntoView({ block: 'nearest' }));
  };

  const callMe = () => {
    setErrors({});
    change({ prefersCall: true, screen: 3, eventIds: { other: crypto.randomUUID(), ...draft.eventIds } });
    window.scrollTo(0, 0);
    requestAnimationFrame(() => heading.current?.focus());
  };

  const setVaccine = (id: string, patch: Partial<VaccineAnswer>) =>
    change({ vaccines: draft.vaccines.map((v) => (v.id === id ? { ...v, ...patch } : v)), prefersCall: false });

  return (
    <Page>
      <form ref={form} noValidate onSubmit={(e) => { e.preventDefault(); void next(); }} className="space-y-6">
        <div>
          <p className="text-base text-slate-700">Paso {draft.screen} de 3</p>
          <div role="progressbar" aria-label="Avance" aria-valuemin={0} aria-valuemax={3} aria-valuenow={draft.screen} className="mt-1 h-3 rounded-full bg-slate-200">
            <div className="h-3 rounded-full bg-[#0A4B8F]" style={{ width: `${(draft.screen / 3) * 100}%` }} />
          </div>
          <h1 ref={heading} tabIndex={-1} className="mt-4 text-3xl font-bold text-[#0A4B8F] outline-none">{TITLES[draft.screen - 1]}</h1>
        </div>

        {draft.screen === 1 && (
          <>
            {mode === 'staff' && (
              <Choices legend="¿Cómo llegó este reporte?" columns={2} value={draft.source} onChange={(v) => change({ source: v as ReportDraft['source'] })}
                options={[{ value: 'Paper', label: 'En papel' }, { value: 'Phone', label: 'Por teléfono' }]} />
            )}
            {mode === 'family' && (
              <p className="text-lg text-slate-800">
                Cuéntenos lo que pasó después de la vacuna. Son unos dos minutos. <Link to="/report/profesional" className="text-[#0A4B8F] underline">Soy personal de salud</Link>
              </p>
            )}
            <Choices legend="¿Tiene alguna de estas señales?" hint="Marque las que tenga. Si no tiene ninguna, siga." multiple columns={1}
              options={WARNING_SIGNS.map((s) => ({ value: s.key, label: s.label }))} value={draft.signs} onChange={toggle} />
            <div ref={alarm}>
              {hasWarning(draft) && mode !== 'staff' && (
                <Notice tone="danger" role="alert" title="Busque atención médica ahora mismo.">
                  {/* PENDIENTE DE VALIDAR: texto que deben aprobar los médicos del Instituto */}
                  <p>Vaya al policlínico o al hospital más cercano, o llame al 104. El reporte puede esperar: lo que ya escribió queda guardado en este teléfono.</p>
                </Notice>
              )}
            </div>
            <Choices legend="¿Qué más le pasa?" multiple columns={2} options={COMMON_SIGNS.map((s) => ({ value: s.key, label: s.label }))} value={draft.signs} onChange={toggle} />
            <TextArea label="Cuéntelo con sus palabras" hint="Si quiere. También sirve si lo que tiene no está en la lista." maxLength={2000} value={draft.narrative}
              onChange={(e) => change({ narrative: e.target.value, prefersCall: false, eventIds: { other: crypto.randomUUID(), ...draft.eventIds } })} />
            <FieldError text={errors.signs} />
          </>
        )}

        {draft.screen === 2 && (
          <>
            {draft.vaccines.map((v, n) => (
              <div key={v.id} className="space-y-6">
                {n > 0 && (
                  <div className="flex items-center justify-between border-t-2 pt-4">
                    <h2 className="text-xl font-bold">Otra vacuna</h2>
                    <Button tone="quiet" onClick={() => change({ vaccines: draft.vaccines.filter((x) => x.id !== v.id) })}>Quitar</Button>
                  </div>
                )}
                <Choices legend="¿Cuál fue?" columns={1} error={errors[`vaccine-${v.id}`]} value={v.choice}
                  onChange={(choice) => setVaccine(v.id, { choice, name: vaccines.find((x) => x.id === choice)?.name ?? '' })}
                  options={[{ value: 'unknown', label: 'No sé cuál' }, ...vaccines.map((x) => ({ value: x.id, label: x.name })), { value: 'other', label: 'Otra (la escribo)' }]} />
                {v.choice === 'other' && <TextField label="Nombre de la vacuna, como lo recuerde" maxLength={150} value={v.name} onChange={(e) => setVaccine(v.id, { name: e.target.value })} />}
                <Choices legend="¿Cuándo se la pusieron?" columns={2} error={errors[`when-${v.id}`]} value={v.when} onChange={(when) => setVaccine(v.id, { when: when as When })}
                  options={[{ value: 'today', label: 'Hoy' }, { value: 'yesterday', label: 'Ayer' }, { value: 'days', label: 'Hace unos días' }, { value: 'date', label: 'Sé la fecha' }, { value: 'unknown', label: 'No me acuerdo' }]} />
                {v.when === 'date' && <TextField type="date" label="Fecha" max={dayBefore(0)} value={v.date} error={errors[`date-${v.id}`]} onChange={(e) => setVaccine(v.id, { date: e.target.value })} />}
              </div>
            ))}
            <Button tone="quiet" onClick={() => change({ vaccines: [...draft.vaccines, emptyVaccine()] })}>+ Le pusieron otra vacuna</Button>
          </>
        )}

        {draft.screen === 3 && (
          <>
            {draft.prefersCall && <Notice>Está bien: le llamamos y nos lo cuenta. Solo díganos a quién y a qué teléfono.</Notice>}
            <TextField label="Nombre o iniciales de la persona vacunada" autoComplete="off" maxLength={150} value={draft.name} error={errors.name} onChange={(e) => change({ name: e.target.value })} />
            <div className="grid grid-cols-2 gap-3">
              <TextField label="Edad" inputMode="decimal" maxLength={4} value={draft.age} error={errors.age} onChange={(e) => change({ age: e.target.value })} />
              <SelectField label="¿Años o meses?" value={draft.ageUnit} onChange={(e) => change({ ageUnit: e.target.value as ReportDraft['ageUnit'] })}>
                <option value="years">años</option>
                <option value="months">meses</option>
              </SelectField>
            </div>
            <Choices legend="Sexo" columns={2} error={errors.sex} value={draft.sex} onChange={(sex) => change({ sex })}
              options={[{ value: 'Female', label: 'Mujer' }, { value: 'Male', label: 'Hombre' }, { value: 'Unknown', label: 'Prefiero no decirlo' }]} />
            <div className="space-y-3">
              <TextField label={mode === 'staff' ? 'Teléfono de la familia' : '¿A qué teléfono le llamamos?'} type="tel" inputMode="tel" autoComplete="tel" maxLength={20} value={draft.phone} error={errors.contact} onChange={(e) => change({ phone: e.target.value })} />
              <TextField label={draft.prefersCall ? 'Correo, si quiere' : 'O un correo, si lo prefiere'} type="email" autoComplete="email" maxLength={100} value={draft.email} error={errors.email} onChange={(e) => change({ email: e.target.value })} />
            </div>
            <SelectField label="Municipio donde vive (si quiere)" hint="Así le llega antes al médico que le toca." value={draft.municipalityId} onChange={(e) => change({ municipalityId: e.target.value })}>
              <option value="">Prefiero no decirlo</option>
              {PROVINCES_DATA.map((p) => (
                <optgroup key={p.id} label={p.name}>{p.municipalities.map(([id, name]) => <option key={id} value={id}>{name}</option>)}</optgroup>
              ))}
            </SelectField>
            {mode === 'professional' && (
              <div className="space-y-4 border-t-2 pt-4">
                <h2 className="text-xl font-bold">Sus datos, si quiere darlos</h2>
                <TextField label="Nombre" autoComplete="name" maxLength={150} value={draft.professional.name} onChange={(e) => change({ professional: { ...draft.professional, name: e.target.value } })} />
                <TextField label="Registro profesional" maxLength={30} value={draft.professional.license} onChange={(e) => change({ professional: { ...draft.professional, license: e.target.value } })} />
                <TextField label="Centro de trabajo" maxLength={100} value={draft.professional.institution} onChange={(e) => change({ professional: { ...draft.professional, institution: e.target.value } })} />
              </div>
            )}
            <p className="text-base text-slate-700">Lo leen el jefe de vacunación de su municipio y el médico que revisa el caso. Se usa para cuidar la salud y vigilar las vacunas, para nada más.</p>
          </>
        )}

        {/* People do not see this field; automatic senders fill it in. */}
        <div aria-hidden="true" className="absolute -left-[9999px] h-0 overflow-hidden">
          <label>No escriba aquí<input tabIndex={-1} autoComplete="off" value={trap} onChange={(e) => setTrap(e.target.value)} /></label>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <Button type="submit" className="grow" disabled={sending}>{draft.screen < 3 ? 'Siguiente' : 'Enviar'}</Button>
          {draft.screen > 1 && <Button tone="plain" onClick={() => go(draft.screen - 1)}>Atrás</Button>}
        </div>
        {mode === 'family' && draft.screen < 3 && <Button tone="plain" className="w-full" onClick={callMe}>Prefiero que me llamen</Button>}
        <p className="text-base text-slate-700">Lo que escribe se guarda solo en este teléfono, hasta {DRAFT_DAYS} días. Si el teléfono es de otra persona, use «Borrar» en <Link className="underline" to="/track-report">Mis reportes</Link> al terminar.</p>
      </form>
    </Page>
  );
}

/** "Seguir donde lo dejé" or "Empezar de nuevo". */
export function ResumeDraft({ savedAt, onResume, onRestart }: { savedAt: number; onResume: () => void; onRestart: () => void }) {
  return (
    <Page>
      <div className="space-y-5">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Hay un reporte a medias</h1>
        <p className="text-lg">Lo dejó el {formatMoment(savedAt)}. Está todo guardado en este teléfono.</p>
        <Button className="w-full" onClick={onResume}>Seguir donde lo dejé</Button>
        <Button tone="plain" className="w-full" onClick={onRestart}>Empezar de nuevo</Button>
        <p className="text-base text-slate-700">Si empieza de nuevo, lo anterior se borra.</p>
      </div>
    </Page>
  );
}
