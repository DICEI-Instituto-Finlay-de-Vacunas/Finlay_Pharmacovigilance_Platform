import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { BusyNotice, Button, Choices, Notice, Page, TextArea, TextField } from '../../ui/kit';
import { busyUntil, enqueue, flush, useOutbox } from '../../offline/outbox';
import { deleteDraft } from '../../offline/drafts';
import { hasWarning, type Mode, type ReportDraft } from './model';

/** What happened with the report, in words that anybody understands. "Enviado" is only said when the server confirms. */
export function ReportResult({ draft, draftId, mode, onCorrect, onAnother }: {
  draft: ReportDraft; draftId: string; mode: Mode; onCorrect: () => void; onAnother: () => void;
}) {
  const { items, sending } = useOutbox();
  const item = items.find((i) => i.id === draft.id);
  const heading = useRef<HTMLHeadingElement>(null);
  const state = item?.state === 'pending' ? (sending === item.id ? 'sending' : 'pending') : item?.state;

  useEffect(() => heading.current?.focus(), [state]);
  useEffect(() => {
    if (state === 'sent' || state === 'pending') void deleteDraft(draftId);
  }, [state, draftId]);

  return (
    <Page>
      <div className="space-y-6">
        <div aria-live="polite" className="space-y-4">
          {(state === 'sending' || !state) && (
            <>
              <h1 ref={heading} tabIndex={-1} className="text-3xl font-bold text-[#0A4B8F] outline-none">Enviando…</h1>
              <p className="text-lg">Ya está guardado en este teléfono. Puede tardar un poco si la conexión es lenta.</p>
            </>
          )}
          {state === 'pending' && (
            <>
              <h1 ref={heading} tabIndex={-1} className="text-3xl font-bold text-[#0A4B8F] outline-none">Guardado</h1>
              {busyUntil(items) ? <BusyNotice until={busyUntil(items)} /> : (
                <>
                  <Notice tone="warning" title="Pendiente de enviar">
                    <p>Se enviará cuando haya conexión. Abra esta página cuando la tenga.</p>
                  </Notice>
                  <Button className="w-full" onClick={() => void flush(true)}>Enviar ahora</Button>
                </>
              )}
            </>
          )}
          {state === 'sent' && (
            <>
              <h1 ref={heading} tabIndex={-1} className="text-3xl font-bold text-[#1F5329] outline-none">Enviado. Gracias.</h1>
              <Notice tone="success">
                <p>El código de su reporte es</p>
                <p data-testid="code" className="my-1 font-mono text-4xl font-bold tracking-widest">{item?.code}</p>
                <p>Anótelo: con él puede ver cómo va, o decirlo por teléfono.</p>
              </Notice>
              <div className="space-y-2 text-lg">
                <h2 className="text-xl font-bold">¿Qué pasa ahora?</h2>
                <p>Un médico va a leer lo que contó. Si necesita saber algo más, le llamará o le escribirá.</p>
              </div>
            </>
          )}
          {state === 'rejected' && (
            <>
              <h1 ref={heading} tabIndex={-1} className="text-3xl font-bold text-[#B91C1C] outline-none">Hay algo que corregir</h1>
              <Notice tone="danger"><p>{item?.error}</p><p>Lo demás sigue escrito: no tiene que empezar otra vez.</p></Notice>
              <Button className="w-full" onClick={onCorrect}>Corregir</Button>
            </>
          )}
        </div>

        {hasWarning(draft) && mode !== 'staff' && (
          <Notice tone="danger" title="Si sigue con señales de alarma, busque atención médica ahora mismo.">
            {/* PENDIENTE DE VALIDAR: texto que deben aprobar los médicos del Instituto */}
            <p>Enviar este reporte no sustituye al médico.</p>
          </Notice>
        )}

        {(state === 'sent' || state === 'pending') && <MoreDetails draft={draft} mode={mode} />}

        <div className="flex flex-wrap gap-3 border-t-2 pt-4">
          <Button tone="plain" onClick={onAnother}>Hacer otro reporte</Button>
          <Link to={mode === 'staff' ? '/assigned-reports' : '/track-report'} className="inline-flex min-h-12 items-center px-3 text-lg text-[#0A4B8F] underline">{mode === 'staff' ? 'Ir a mis reportes' : 'Mis reportes'}</Link>
        </div>
      </div>
    </Page>
  );
}

const EMPTY = { lot: '', center: '', doseNumber: '', visited: '', fullName: '', relationship: '', address: '', currentMedications: '', allergies: '', medicalHistory: '', isPregnant: '' };

/** "¿Tiene un minuto más?": everything optional, after the report is already safe. */
function MoreDetails({ draft, mode }: { draft: ReportDraft; mode: Mode }) {
  const [open, setOpen] = useState(false);
  const [saved, setSaved] = useState(false);
  const [v, setV] = useState(EMPTY);
  const set = (patch: Partial<typeof EMPTY>) => setV((x) => ({ ...x, ...patch }));
  if (mode === 'staff') return null; // the reviewer completes the data in the review
  if (saved) return <Notice tone="success" title="Gracias. Lo añadimos a su reporte." />;
  if (!open) return (
    <div className="space-y-2">
      <h2 className="text-xl font-bold">¿Tiene un minuto más?</h2>
      <p className="text-lg">Algunos datos ayudan al médico: el lote de la vacuna, si toma medicinas… Ninguno es obligatorio.</p>
      <Button tone="plain" onClick={() => setOpen(true)}>Añadir datos</Button>
    </div>
  );

  const vaccination = draft.vaccines.find((x) => x.choice || x.when)?.id;
  const event = draft.eventIds[draft.signs[0] ?? 'other'];
  const woman = draft.sex === 'Female' && (draft.ageUnit === 'months' ? 0 : Number(draft.age) || 0) >= 10;

  const save = async () => {
    const all = [
      ...(vaccination ? (['lot', 'center', 'doseNumber'] as const).map((field) => ({ target: `vaccination:${vaccination}`, field, value: v[field] })) : []),
      ...(v.visited === 'hospital' ? [{ target: `event:${event}`, field: 'wasHospitalized', value: 'true' }] : []),
      ...(v.visited === 'emergency' ? [{ target: `event:${event}`, field: 'wentToEmergencyRoom', value: 'true' }] : []),
      ...(v.visited === 'doctor' ? [{ target: `event:${event}`, field: 'visitedDoctor', value: 'true' }] : []),
      ...(v.visited === 'no' ? [{ target: `event:${event}`, field: 'visitedDoctor', value: 'false' }] : []),
      ...(['fullName', 'relationship'] as const).map((field) => ({ target: 'reporter', field, value: v[field] })),
      ...(['address', 'currentMedications', 'allergies', 'medicalHistory', 'isPregnant'] as const).map((field) => ({ target: 'subject', field, value: v[field] })),
    ].filter((f) => f.value.trim());
    if (all.length) await enqueue({ id: crypto.randomUUID(), kind: 'details', label: 'Más datos del reporte', key: draft.id, after: draft.id, body: { fields: all } });
    setSaved(true);
  };

  return (
    <form className="space-y-5" onSubmit={(e) => { e.preventDefault(); void save(); }}>
      <h2 className="text-xl font-bold">Lo que sepa. Lo demás, déjelo en blanco.</h2>
      {vaccination && (
        <>
          <TextField label="Lote de la vacuna" hint="Está en la tarjeta de vacunación." maxLength={50} value={v.lot} onChange={(e) => set({ lot: e.target.value })} />
          <TextField label="¿Dónde lo vacunaron?" hint="Policlínico, consultorio, escuela…" maxLength={150} value={v.center} onChange={(e) => set({ center: e.target.value })} />
        </>
      )}
      <Choices legend="¿Ya lo vio un médico?" value={v.visited} onChange={(visited) => set({ visited })}
        options={[{ value: 'no', label: 'No' }, { value: 'doctor', label: 'Sí, en consulta' }, { value: 'emergency', label: 'Sí, en urgencias' }, { value: 'hospital', label: 'Está ingresado' }]} />
      <TextField label="¿Toma alguna medicina?" maxLength={250} value={v.currentMedications} onChange={(e) => set({ currentMedications: e.target.value })} />
      <TextField label="¿Es alérgico a algo?" maxLength={250} value={v.allergies} onChange={(e) => set({ allergies: e.target.value })} />
      <TextArea label="¿Tiene alguna enfermedad?" maxLength={400} value={v.medicalHistory} onChange={(e) => set({ medicalHistory: e.target.value })} />
      {woman && <Choices legend="¿Está embarazada?" value={v.isPregnant} onChange={(isPregnant) => set({ isPregnant })} options={[{ value: 'true', label: 'Sí' }, { value: 'false', label: 'No' }]} />}
      <TextField label="Dirección" maxLength={250} value={v.address} onChange={(e) => set({ address: e.target.value })} />
      {mode === 'family' && (
        <>
          <Choices legend="¿Quién es usted?" value={v.relationship} onChange={(relationship) => set({ relationship })}
            options={[{ value: 'Self', label: 'La persona vacunada' }, { value: 'Parent', label: 'Madre o padre' }, { value: 'Other', label: 'Otra persona' }]} />
          <TextField label="Su nombre" autoComplete="name" maxLength={150} value={v.fullName} onChange={(e) => set({ fullName: e.target.value })} />
        </>
      )}
      <Button type="submit" className="w-full">Guardar estos datos</Button>
    </form>
  );
}
