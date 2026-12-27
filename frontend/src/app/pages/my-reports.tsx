import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { BusyNotice, Button, Notice, Page, TextField } from '../ui/kit';
import { busyUntil, discard, flush, useOutbox, type OutboxItem } from '../offline/outbox';
import { clearFamilyData } from '../offline/device-data';
import { saveDraft } from '../offline/drafts';
import { formatDateTime, formatMoment } from '../lib/cuba-time';
import { getPublicStatus, type PublicStatus } from '../services/reporting';

const STEPS: Record<string, string> = {
  Submitted: 'Recibido. Falta asignarlo a un médico.',
  Draft: 'Recibido. Estamos viendo si ya nos lo habían contado.',
  Reopened: 'Recibido. Falta asignarlo a un médico.',
  UnderReview: 'Lo está revisando un médico.',
  Approved: 'Un médico ya lo revisó y lo cerró.',
  Closed: 'Cerrado.',
  Rejected: 'Cerrado: este reporte ya nos lo habían contado.',
};

export function Status({ report }: { report: PublicStatus }) {
  return (
    <Notice title={STEPS[report.status] ?? report.status}>
      <ul className="mt-2 space-y-1">
        <li>Recibido: {formatDateTime(report.receivedAt)}</li>
        {report.assignedAt && <li>Asignado a un médico: {formatDateTime(report.assignedAt)}</li>}
        {report.reviewedAt && <li>Revisado: {formatDateTime(report.reviewedAt)}</li>}
      </ul>
    </Notice>
  );
}

/** Reports sent or waiting on this phone, and lookup by code. */
export default function MyReportsPage() {
  const { items, sending } = useOutbox();
  const navigate = useNavigate();
  const mine = items.filter((i) => !i.owner && i.kind === 'report').reverse();
  const waiting = items.some((i) => !i.owner && i.state === 'pending');
  const busyServer = busyUntil(items);
  const [code, setCode] = useState('');
  const [result, setResult] = useState<PublicStatus | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [cleared, setCleared] = useState(false);

  const look = async (value: string) => {
    setBusy(true);
    setError('');
    setResult(null);
    try {
      setResult(await getPublicStatus(value));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const correct = async (item: OutboxItem) => {
    await saveDraft(item.draftKey!, { ...(item.draft as object), screen: 1 });
    await discard(item.id);
    navigate(item.draftKey === 'report:professional' ? '/report/profesional' : '/report');
  };

  return (
    <Page>
      <div className="space-y-8">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Mis reportes</h1>

        <form className="space-y-3" onSubmit={(e: FormEvent) => { e.preventDefault(); if (code.trim()) void look(code); }}>
          <TextField label="Código del reporte" hint="Por ejemplo: K7M-4PQ" autoCapitalize="characters" autoComplete="off" spellCheck={false} maxLength={30} value={code} error={error} onChange={(e) => setCode(e.target.value)} />
          <Button type="submit" className="w-full" disabled={busy}>{busy ? 'Buscando…' : 'Ver cómo va'}</Button>
        </form>
        <div aria-live="polite">{result && <Status report={result} />}</div>

        <section className="space-y-3">
          <h2 className="text-xl font-bold">En este teléfono</h2>
          {!mine.length && <p className="text-lg">No hay reportes. <Link className="text-[#0A4B8F] underline" to="/report">Hacer un reporte</Link></p>}
          <ul className="space-y-3">
            {mine.map((i) => (
              <li key={i.id} className="space-y-2 rounded-lg border-2 border-slate-300 p-4 text-lg">
                <p className="font-semibold">Reporte del {formatMoment(i.createdAt)}</p>
                {i.state === 'sent' && (
                  <>
                    <p>Enviado. Código <strong className="font-mono text-xl">{i.code}</strong></p>
                    <Button tone="plain" onClick={() => { setCode(i.code!); void look(i.code!); window.scrollTo(0, 0); }}>Ver cómo va</Button>
                  </>
                )}
                {i.state === 'pending' && <p>{sending === i.id ? 'Enviando…' : 'Guardado en este teléfono. Pendiente de enviar.'}</p>}
                {i.state === 'rejected' && (
                  <>
                    <p className="font-semibold text-[#B91C1C]">Hay algo que corregir: {i.error}</p>
                    <Button onClick={() => void correct(i)}>Corregir</Button>
                  </>
                )}
              </li>
            ))}
          </ul>
          {waiting && (busyServer ? <BusyNotice until={busyServer} /> : <Button className="w-full" onClick={() => void flush(true)}>Enviar ahora</Button>)}
        </section>

        <section className="space-y-3 border-t-2 pt-6">
          <h2 className="text-xl font-bold">¿El teléfono es de otra persona?</h2>
          {cleared && <Notice tone="success" role="status">Listo. En este teléfono no queda nada de sus reportes.</Notice>}
          {confirming ? (
            <Notice tone="danger" title={waiting ? 'Hay un reporte sin enviar. Si lo borra, se pierde.' : 'Se borrará de este teléfono.'}>
              <p>Los reportes ya enviados no se borran del sistema.</p>
              <div className="mt-3 flex flex-wrap gap-3">
                <Button tone="danger" onClick={async () => { await clearFamilyData(); setConfirming(false); setCleared(true); setResult(null); void flush(); }}>Sí, borrar</Button>
                <Button tone="plain" onClick={() => setConfirming(false)}>No</Button>
              </div>
            </Notice>
          ) : (
            <Button tone="danger" onClick={() => { setCleared(false); setConfirming(true); }}>Borrar lo guardado en este teléfono</Button>
          )}
        </section>
      </div>
    </Page>
  );
}
