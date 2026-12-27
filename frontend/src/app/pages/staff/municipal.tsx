import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useParams, useSearchParams } from 'react-router-dom';
import {
  assign, getDuplicate, getDuplicates, getMunicipalReport, getMunicipalReports, getReviewers, resolveDuplicate,
  type DuplicateSide, type Paged, type ReportDetail, type ReportListItem,
} from '../../services/staff';
import { formatDate, formatDateTime } from '../../lib/cuba-time';
import { CAUSALITY, SIGNIFICANCE, label, optionLabel } from '../../lib/labels';
import { Button, Loading, Notice, Page, TextField } from '../../ui/kit';
import { Box, Datum, FamilyStory, History } from './report-view';
import { Pager, Summary, Tabs, Tag, Tags } from './shared';

const SIZE = 20;
const STATES: Record<string, string> = { 'sin-asignar': 'unassigned', atrasados: 'late', asignados: 'assigned', cerrados: 'done' };

/** What the municipal head does: see what is late, hand out reports and take them back. */
export default function MunicipalPage() {
  const [params, setParams] = useSearchParams();
  const { key: asked } = useLocation(); // changes with every press, also on the tab that is already open
  const view = params.get('ver') ?? 'sin-asignar';
  const page = Number(params.get('pagina') ?? 1);
  const search = params.get('buscar') ?? '';
  const [typed, setTyped] = useState(search);
  const [counts, setCounts] = useState<Record<string, number>>({});
  const [data, setData] = useState<Paged<ReportListItem> | null>(null);
  const [reviewers, setReviewers] = useState<{ id: string; fullName: string }[]>([]);
  const [error, setError] = useState('');
  const [done, setDone] = useState('');

  const show = (change: Record<string, string>) =>
    setParams((p) => { setData(null); p.delete('pagina'); Object.entries(change).forEach(([k, v]) => (v ? p.set(k, v) : p.delete(k))); return p; });

  const load = useCallback(async () => {
    setError('');
    try {
      const count = (state: string) => getMunicipalReports({ state, pageNumber: 1, pageSize: 1 }).then((r) => r.totalCount);
      const [list, unassigned, late, duplicates] = await Promise.all([
        view === 'repetidos' ? null : getMunicipalReports({ state: STATES[view], search, pageNumber: page, pageSize: SIZE }),
        count('unassigned'), count('late'), getDuplicates().then((d) => d.totalCount),
      ]);
      setData(list);
      setCounts({ 'sin-asignar': unassigned, atrasados: late, repetidos: duplicates });
    } catch (e) {
      setError((e as Error).message);
    }
  }, [view, page, search]);

  useEffect(() => void load(), [load, asked]);
  useEffect(() => void getReviewers().then(setReviewers).catch(() => {}), []);

  return (
    <Page wide>
      <div className="space-y-5">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Reportes de mi municipio</h1>
        <Tabs value={view} onChange={(ver) => { setDone(''); setData(null); show({ ver }); }} tabs={[
          { value: 'sin-asignar', label: 'Sin asignar', count: counts['sin-asignar'] }, { value: 'atrasados', label: 'Atrasados', count: counts.atrasados },
          { value: 'asignados', label: 'En revisión' }, { value: 'cerrados', label: 'Cerrados' }, { value: 'repetidos', label: '¿Repetidos?', count: counts.repetidos }]} />
        <div aria-live="polite">{done && <Notice tone="success">{done}</Notice>}</div>
        {error && <Notice tone="danger" role="alert" title={error}><Button tone="plain" onClick={() => void load()}>Volver a intentar</Button></Notice>}

        {view === 'repetidos' ? <Duplicates onDone={(t) => { setDone(t); void load(); }} /> : (
          <>
            <form className="flex flex-wrap items-end gap-3" role="search" onSubmit={(e) => { e.preventDefault(); show({ buscar: typed.trim() }); }}>
              <div className="min-w-56 grow"><TextField label="Buscar" type="search" placeholder="Nombre, código o teléfono" value={typed} onChange={(e) => setTyped(e.target.value)} /></div>
              <Button type="submit" tone="plain">Buscar</Button>
            </form>
            {!data && !error && <Loading />}
            {data && !data.items.length && <p className="text-lg">{{ 'sin-asignar': 'No hay reportes por asignar.', atrasados: 'No hay nada atrasado.' }[view] ?? 'No hay reportes.'}</p>}
            {!reviewers.length && data && view === 'sin-asignar' && <Notice tone="warning">Todavía no hay médicos en su municipio. <Link className="underline" to="/manage-doctors">Añadir un médico</Link></Notice>}
            <ul className="space-y-3">
              {data?.items.map((r) => (
                <li key={r.id} className={`space-y-3 rounded-lg border-2 border-l-8 bg-white p-4 ${r.isUrgent ? 'border-[#B91C1C]' : r.isLate ? 'border-[#B45309]' : 'border-slate-400'}`}>
                  <div className="space-y-1">
                    <Tags report={r} />
                    <Summary report={r} />
                    {r.reviewerName && <p className="text-lg">Lo tiene <strong>{r.reviewerName}</strong> desde el {formatDate(r.assignedAt)}</p>}
                    <Link className="inline-flex min-h-11 items-center text-lg text-[#0A4B8F] underline" to={`/manage-reports/${r.id}`}>Ver el reporte</Link>
                  </div>
                  {view !== 'cerrados' && <AssignRow report={r} reviewers={reviewers} onDone={(t) => { setDone(t); void load(); }} />}
                </li>
              ))}
            </ul>
            {data && <Pager page={page} size={SIZE} total={data.totalCount} onChange={(p) => { show({ pagina: String(p) }); window.scrollTo(0, 0); }} />}
          </>
        )}
      </div>
    </Page>
  );
}

function AssignRow({ report, reviewers, onDone }: { report: ReportListItem; reviewers: { id: string; fullName: string }[]; onDone: (text: string) => void }) {
  const [reviewer, setReviewer] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const others = reviewers.filter((d) => d.fullName !== report.reviewerName);

  const save = async () => {
    setBusy(true);
    setError('');
    try {
      await assign(report.id, reviewer, !!report.reviewerName);
      onDone(`${report.notificationNumber} es ahora de ${reviewers.find((d) => d.id === reviewer)?.fullName}.`);
    } catch (e) {
      setError((e as Error).message);
      setBusy(false);
    }
  };

  return (
    <div className="flex flex-wrap items-center gap-3">
      <select aria-label={`Médico para ${report.notificationNumber}`} value={reviewer} onChange={(e) => setReviewer(e.target.value)} className="min-h-12 min-w-48 grow rounded-lg border-2 border-slate-500 bg-white px-3 text-lg">
        <option value="">{report.reviewerName ? 'Pasar a otro médico…' : 'Elija un médico…'}</option>
        {others.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
      </select>
      <Button disabled={!reviewer || busy} onClick={() => void save()}>{report.reviewerName ? 'Reasignar' : 'Asignar'}</Button>
      {error && <p role="alert" className="w-full text-lg font-semibold text-[#B91C1C]">{error}</p>}
    </div>
  );
}

function Duplicates({ onDone }: { onDone: (text: string) => void }) {
  const [pairs, setPairs] = useState<{ id: string; aefiReportOriginal: DuplicateSide; aefiReportCopy: DuplicateSide }[] | null>(null);
  const [error, setError] = useState('');
  const load = useCallback(async () => {
    try {
      const { items } = await getDuplicates();
      setPairs(await Promise.all(items.map(async (d) => ({ id: d.id, ...(await getDuplicate(d.id)) }))));
    } catch (e) {
      setError((e as Error).message);
    }
  }, []);
  useEffect(() => void load(), [load]);

  const decide = async (id: string, verdict: 'ConfirmedDuplicate' | 'SeparateAsNew') => {
    try {
      await resolveDuplicate(id, verdict);
      onDone(verdict === 'ConfirmedDuplicate' ? 'Anotado: era el mismo caso.' : 'Anotado: son dos casos. El segundo ya está en «Sin asignar».');
      await load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  if (error) return <Notice tone="danger" role="alert">{error}</Notice>;
  if (!pairs) return <Loading />;
  if (!pairs.length) return <p className="text-lg">No hay reportes que parezcan repetidos.</p>;
  const Side = ({ title, r }: { title: string; r: DuplicateSide }) => (
    <dl className="rounded border-2 border-slate-300 p-3">
      <p className="font-bold">{title}: {r.notificationNumber}</p>
      <Datum name="Persona" value={r.vaccinatedSubject.fullName} />
      <Datum name="Vacuna" value={r.vaccinations.map((v) => v.vaccineName).filter(Boolean).join(', ')} />
      <Datum name="Escrito el" value={formatDateTime(r.reportDate)} />
      <Datum name="Estado" value={label(r.status)} />
      <div><Link className="inline-flex min-h-11 items-center text-lg text-[#0A4B8F] underline" aria-label={`Ver el reporte ${r.notificationNumber}`} to={`/manage-reports/${r.id}`}>Ver lo que contaron</Link></div>
    </dl>
  );
  return (
    <ul className="space-y-4">
      {pairs.map((p) => (
        <li key={p.id} className="space-y-3 rounded-lg border-2 border-slate-400 bg-white p-4">
          <p className="text-lg">¿Cuentan lo mismo de la misma persona?</p>
          <div className="grid gap-3 sm:grid-cols-2"><Side title="Primero" r={p.aefiReportOriginal} /><Side title="Segundo" r={p.aefiReportCopy} /></div>
          <div className="flex flex-wrap gap-3">
            <Button onClick={() => void decide(p.id, 'SeparateAsNew')}>Son dos casos</Button>
            <Button tone="plain" onClick={() => void decide(p.id, 'ConfirmedDuplicate')}>Es el mismo caso</Button>
          </div>
        </li>
      ))}
    </ul>
  );
}

export function MunicipalReportPage() {
  const { id = '' } = useParams();
  const [report, setReport] = useState<ReportDetail | null>(null);
  const [error, setError] = useState('');
  useEffect(() => void getMunicipalReport(id).then(setReport).catch((e: Error) => setError(e.message)), [id]);
  if (error) return <Page wide><Notice tone="danger" role="alert">{error}</Notice></Page>;
  if (!report) return <Loading />;
  return (
    <Page wide>
      <div className="space-y-5">
        <Link to="/manage-reports" className="inline-flex min-h-11 items-center text-lg text-[#0A4B8F] underline">Volver a los reportes</Link>
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Reporte {report.notificationNumber}</h1>
        <p className="flex flex-wrap gap-2"><Tag tone="info">{label(report.status)}</Tag>{report.isUrgent && <Tag tone="danger">Señales de alarma</Tag>}</p>
        <FamilyStory report={report} />
        <History report={report} />
        {report.assignment && (
          <Box title="Revisión">
            <dl className="grid gap-x-6 sm:grid-cols-3">
              <Datum name="Médico" value={report.assignment.reviewerName} />
              <Datum name="Asignado" value={formatDateTime(report.assignment.assignedAt)} />
              {report.review ? (
                <>
                  <Datum name="Cerrado" value={formatDateTime(report.review.reviewedAt)} />
                  <Datum name="Causalidad" value={optionLabel(CAUSALITY, report.review.causality)} />
                  <Datum name="Relevancia" value={optionLabel(SIGNIFICANCE, report.review.clinicalSignificance)} />
                </>
              ) : <Datum name="Para antes del" value={formatDate(report.assignment.dueAt)} />}
            </dl>
          </Box>
        )}
      </div>
    </Page>
  );
}
