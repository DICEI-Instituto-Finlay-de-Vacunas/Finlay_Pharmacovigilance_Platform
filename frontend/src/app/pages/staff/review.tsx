import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { PROVINCES_DATA } from '../../data/municipalities';
import { deleteDraft, loadDraft, saveDraft } from '../../offline/drafts';
import { discard, enqueue, useOutbox } from '../../offline/outbox';
import { getSymptoms, getVaccines, type CatalogItem } from '../../services/reporting';
import { getMyReport, type Fresh, type ReportDetail, type ReportEvent } from '../../services/staff';
import { dayBefore, formatDate, formatDateTime, formatMoment } from '../../lib/cuba-time';
import { CAUSALITY, SIGNIFICANCE, age, label, optionLabel, yesNo } from '../../lib/labels';
import { Button, Choices, FieldError, Loading, Notice, Page } from '../../ui/kit';
import { Box, Datum, FamilyStory, History, vaccineWhen } from './report-view';

interface Clinical { laboratoryResults?: string; medDRACode?: string; retClassification?: string }
interface ReviewDraft {
  key: string;
  version: number;
  causality: string;
  significance: string;
  /** "target|field" → value */
  completions: Record<string, string>;
  clinical: Record<string, Clinical>;
}

const newReview = (version: number): ReviewDraft => ({ key: crypto.randomUUID(), version, causality: '', significance: '', completions: {}, clinical: {} });

const INPUT = 'w-full min-h-11 rounded-lg border-2 border-slate-500 bg-white px-2 text-lg not-italic text-slate-900 focus:border-[#0A4B8F] focus:outline-3 focus:outline-[#F59E0B]';
const YES_NO: [string, string][] = [['true', 'Sí'], ['false', 'No']];
const codes = (...list: string[]): [string, string][] => list.map((c) => [c, label(c)]);

export default function ReviewPage() {
  const { id = '' } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const draftId = `review:${user!.id}:${id}`;
  const [data, setData] = useState<Fresh<ReportDetail> | null>(null);
  const [review, setReview] = useState<ReviewDraft | null>(null);
  const [error, setError] = useState('');
  const [missing, setMissing] = useState<{ causality?: string; significance?: string }>({});
  const [changed, setChanged] = useState(false);
  const [restored, setRestored] = useState(false);
  const [vaccines, setVaccines] = useState<CatalogItem[]>([]);
  const [symptoms, setSymptoms] = useState<CatalogItem[]>([]);
  const { items } = useOutbox();
  const queued = items.find((i) => i.kind === 'review' && i.subject === id && i.state !== 'sent' && i.owner === user!.id);
  const form = useRef<HTMLFormElement>(null);

  const load = useCallback(async () => {
    setError('');
    try {
      const fresh = await getMyReport(user!.id, id);
      const stored = await loadDraft<ReviewDraft>(draftId);
      setData(fresh);
      setRestored(!!stored);
      setChanged(!!stored && stored.value.version !== fresh.value.version);
      setReview(stored?.value ?? newReview(fresh.value.version));
    } catch (e) {
      setError((e as Error).message);
    }
  }, [user, id, draftId]);

  useEffect(() => {
    void load();
    void getVaccines().then(setVaccines);
    void getSymptoms().then(setSymptoms);
  }, [load]);

  if (error && !data) return <Page wide><Notice tone="danger" role="alert" title={error}><Link className="underline" to="/assigned-reports">Volver a mis reportes</Link></Notice></Page>;
  if (!data || !review) return <Loading />;
  const report = data.value;
  const closed = !!report.review;

  const change = (patch: Partial<ReviewDraft>) => {
    const next = { ...review, ...patch };
    setReview(next);
    void saveDraft(draftId, next);
  };
  const complete = (key: string, value: string) => {
    const completions = { ...review.completions };
    if (value) completions[key] = value;
    else delete completions[key];
    change({ completions });
  };

  const submit = async () => {
    const problems = {
      ...(!review.causality && { causality: 'Marque la causalidad.' }),
      ...(!review.significance && { significance: 'Marque la relevancia.' }),
    };
    setMissing(problems);
    if (Object.keys(problems).length) {
      requestAnimationFrame(() => form.current?.querySelector('[data-error]')?.scrollIntoView({ block: 'center' }));
      return;
    }
    // Another key if the report changed: it is another evaluation, over other data.
    const key = review.version === report.version ? review.key : crypto.randomUUID();
    await enqueue({
      id: key,
      kind: 'review',
      owner: user!.id,
      subject: report.id,
      label: `Evaluación ${report.notificationNumber}`,
      draft: { ...review, key },
      draftKey: draftId,
      body: {
        reportId: report.id,
        version: report.version,
        causality: review.causality,
        clinicalSignificance: review.significance,
        reviewedAt: new Date().toISOString(),
        completions: Object.entries(review.completions).map(([k, value]) => { const [target, field] = k.split('|'); return { target, field, value: value.trim() }; }),
        clinicalMedicalReviews: report.events.map((e) => ({ adverseEventId: e.id, ...review.clinical[e.id] })),
      },
    });
    await deleteDraft(draftId);
    navigate('/assigned-reports');
  };

  const reopen = async () => {
    await saveDraft(draftId, queued!.draft);
    await discard(queued!.id);
    await load();
  };

  // ---- fields to complete ----
  const fill = (target: string, field: string, options?: [string, string][], type = 'text') => {
    if (closed || queued) return undefined;
    const key = `${target}|${field}`;
    const common = { 'aria-label': `Completar: ${field}`, className: INPUT, value: review.completions[key] ?? '' };
    return options ? (
      <select {...common} onChange={(e) => complete(key, e.target.value)}><option value="">No informado</option>{options.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select>
    ) : (
      <input {...common} type={type} max={type === 'date' ? dayBefore(0) : undefined} placeholder="No informado" onChange={(e) => complete(key, e.target.value)} />
    );
  };
  const months = (target: string) => {
    if (closed || queued) return undefined;
    const key = `${target}|ageMonths`;
    const value = review.completions[key];
    return <input aria-label="Completar: edad en años" className={INPUT} inputMode="numeric" placeholder="No informado (años)" value={value ? Number(value) / 12 : ''} onChange={(e) => complete(key, /^\d{1,3}$/.test(e.target.value) ? String(Number(e.target.value) * 12) : '')} />;
  };
  const municipality = fill('subject', 'municipalityId', PROVINCES_DATA.flatMap((p) => p.municipalities.map(([v, name]) => [String(v), `${name} (${p.name})`] as [string, string])));

  const { subject, reporter } = report;

  return (
    <Page wide>
      <form ref={form} noValidate className="space-y-5" onSubmit={(e) => { e.preventDefault(); void submit(); }}
        onKeyDown={(e) => { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); void submit(); } }}>
        <div>
          <Link to="/assigned-reports" className="inline-flex min-h-11 items-center text-lg text-[#0A4B8F] underline">Volver a mis reportes</Link>
          <h1 className="text-3xl font-bold text-[#0A4B8F]">Reporte {report.notificationNumber}</h1>
          {report.assignment && !closed && <p className={`text-lg ${report.assignment.isLate ? 'font-bold text-[#B91C1C]' : ''}`}>{report.assignment.isLate ? 'Atrasado: era' : 'Para antes'} del {formatDate(report.assignment.dueAt)}</p>}
        </div>

        {data.savedAt && <Notice tone="warning">Sin conexión. Datos del {formatMoment(data.savedAt)}. Puede evaluarlo: se enviará cuando vuelva la conexión.</Notice>}
        {queued?.state === 'pending' && <Notice tone="warning" title="Ya lo evaluó. Está guardado en este equipo, pendiente de enviar."><Button tone="plain" onClick={() => void reopen()}>Cambiar algo</Button></Notice>}
        {queued?.state === 'rejected' && (
          <Notice tone="danger" role="alert" title={queued.error}>
            <p>{queued.status === 403 ? 'Su evaluación no se envió.' : 'No se perdió nada de lo que escribió.'}</p>
            {queued.status !== 403 && <Button tone="plain" onClick={() => void reopen()}>Ver los datos nuevos y seguir</Button>}
            {queued.status === 403 && <Button tone="danger" onClick={async () => { await discard(queued.id); navigate('/assigned-reports'); }}>Borrar mi evaluación</Button>}
          </Notice>
        )}
        {!queued && changed && <Notice tone="warning" title="El reporte cambió desde que usted empezó.">Mire «Datos añadidos después» antes de cerrarlo. Lo que usted escribió sigue aquí.</Notice>}
        {!queued && !changed && restored && !closed && <Notice>Seguimos donde lo dejó. Lo que escribe se guarda solo en este equipo.</Notice>}

        <FamilyStory report={report} />
        <History report={report} />

        <Box title="Datos del caso">
          {!closed && !queued && <p className="text-base text-slate-700">Complete lo que averigüe. Nada es obligatorio y queda anotado que lo aportó usted.</p>}
          <dl className="grid gap-x-6 sm:grid-cols-2 lg:grid-cols-3">
            <Datum name="Nombre" value={subject.fullName}>{fill('subject', 'fullName')}</Datum>
            <Datum name="Carné de identidad" value={subject.identityNumber}>{fill('subject', 'identityNumber')}</Datum>
            <Datum name="Edad" value={age(subject.ageMonths)}>{months('subject')}</Datum>
            <Datum name="Sexo" value={label(subject.gender)}>{fill('subject', 'gender', codes('Female', 'Male'))}</Datum>
            {subject.gender !== 'Male' && <Datum name="Embarazada" value={yesNo(subject.isPregnant)}>{fill('subject', 'isPregnant', YES_NO)}</Datum>}
            <Datum name="Municipio" value={subject.municipalityName}>{municipality}</Datum>
            <Datum name="Dirección" value={subject.address}>{fill('subject', 'address')}</Datum>
            <Datum name="Teléfono de contacto" value={reporter.phoneNumber}>{fill('reporter', 'phoneNumber', undefined, 'tel')}</Datum>
            <Datum name="Medicinas que toma" value={subject.currentMedications}>{fill('subject', 'currentMedications')}</Datum>
            <Datum name="Alergias" value={subject.allergies}>{fill('subject', 'allergies')}</Datum>
            <Datum name="Enfermedades" value={subject.medicalHistory}>{fill('subject', 'medicalHistory')}</Datum>
          </dl>
        </Box>

        {report.vaccinations.map((v, n) => {
          const t = `vaccination:${v.id}`;
          return (
            <Box key={v.id} title={report.vaccinations.length > 1 ? `Vacuna ${n + 1}` : 'Vacuna'}>
              <dl className="grid gap-x-6 sm:grid-cols-2 lg:grid-cols-3">
                <Datum name="Vacuna" value={v.vaccineName}>{fill(t, 'vaccineId', vaccines.map((x) => [x.id, x.name]))}</Datum>
                <Datum name="Fecha" value={v.administrationDate ? vaccineWhen(v, report.reportDate) : undefined}>{fill(t, 'administrationDate', undefined, 'date')}</Datum>
                <Datum name="Lote" value={v.lot}>{fill(t, 'lot')}</Datum>
                <Datum name="Dosis" value={label(v.doseNumber)}>{fill(t, 'doseNumber', codes('Primera', 'Segunda', 'Tercera', 'Refuerzo', 'Única'))}</Datum>
                <Datum name="Lugar del cuerpo" value={label(v.site)}>{fill(t, 'site', codes('LeftArm', 'RightArm', 'LeftThigh', 'RightThigh'))}</Datum>
                <Datum name="Dónde lo vacunaron" value={v.center}>{fill(t, 'center')}</Datum>
              </dl>
            </Box>
          );
        })}

        {report.events.map((e, n) => (
          <EventBox key={e.id} event={e} title={`Síntoma ${n + 1} de ${report.events.length}: ${e.reportedAs ?? e.symptomName ?? 'sin informar'}`} readOnly={closed || !!queued}
            symptoms={symptoms} fill={(field, options, type) => fill(`event:${e.id}`, field, options, type)}
            clinical={review.clinical[e.id] ?? e} onClinical={(c) => change({ clinical: { ...review.clinical, [e.id]: { ...review.clinical[e.id], ...c } } })} />
        ))}

        {closed ? (
          <Box title="Evaluación">
            <dl className="grid gap-x-6 sm:grid-cols-3">
              <Datum name="Causalidad" value={optionLabel(CAUSALITY, report.review!.causality)} />
              <Datum name="Relevancia" value={optionLabel(SIGNIFICANCE, report.review!.clinicalSignificance)} />
              <Datum name="Cerrado" value={formatDateTime(report.review!.reviewedAt)} />
            </dl>
          </Box>
        ) : !queued && (
          <Box title="Su evaluación">
            <Choices legend="¿La causó la vacuna?" columns={3} options={CAUSALITY} value={review.causality} onChange={(causality) => { change({ causality }); setMissing((m) => ({ ...m, causality: undefined })); }} />
            <FieldError text={missing.causality} />
            <Choices legend="Relevancia clínica" columns={2} options={SIGNIFICANCE} value={review.significance} onChange={(significance) => { change({ significance }); setMissing((m) => ({ ...m, significance: undefined })); }} />
            <FieldError text={missing.significance} />
            <Button type="submit" className="w-full">Cerrar el reporte</Button>
            <p className="text-base text-slate-700">También con Ctrl + Entrar.</p>
          </Box>
        )}
      </form>
    </Page>
  );
}

function EventBox({ event: e, title, readOnly, symptoms, fill, clinical, onClinical }: {
  event: ReportEvent; title: string; readOnly: boolean; symptoms: CatalogItem[]; clinical: Clinical; onClinical: (c: Clinical) => void;
  fill: (field: string, options?: [string, string][], type?: string) => React.ReactNode;
}) {
  const text = (name: string, field: keyof Clinical, max: number) =>
    readOnly ? <Datum name={name} value={clinical[field]} /> : (
      <label className="block py-1"><span className="text-base text-slate-700">{name}</span>
        <input className={INPUT} maxLength={max} value={clinical[field] ?? ''} onChange={(x) => onClinical({ [field]: x.target.value })} /></label>
    );
  return (
    <Box title={title}>
      <dl className="grid gap-x-6 sm:grid-cols-2 lg:grid-cols-4">
        <Datum name="En el catálogo" value={e.symptomName}>{fill('symptomId', symptoms.map((x) => [x.id, x.name]))}</Datum>
        <Datum name="Gravedad" value={label(e.severityLevel)}>{fill('severityLevel', codes('NonSerious', 'Serious'))}</Datum>
        <Datum name="Intensidad" value={label(e.intensity)}>{fill('intensity', codes('Mild', 'Moderate', 'Severe'))}</Datum>
        <Datum name="Cómo está" value={label(e.currentStatus)}>{fill('currentStatus', codes('Recovered', 'Recovering', 'NotRecovered', 'RecoveredWithSequelae', 'Fatal'))}</Datum>
        <Datum name="Empezó" value={formatDate(e.startDate)}>{fill('startDate', undefined, 'date')}</Datum>
        <Datum name="Terminó" value={formatDate(e.finishDate)}>{fill('finishDate', undefined, 'date')}</Datum>
      </dl>
      <details>
        <summary className="min-h-11 cursor-pointer text-lg font-semibold text-[#0A4B8F]">Consecuencias, laboratorio y códigos</summary>
        <dl className="grid gap-x-6 sm:grid-cols-2 lg:grid-cols-3">
          <Datum name="Lo vio un médico" value={yesNo(e.visitedDoctor)}>{fill('visitedDoctor', YES_NO)}</Datum>
          <Datum name="Fue a urgencias" value={yesNo(e.wentToEmergencyRoom)}>{fill('wentToEmergencyRoom', YES_NO)}</Datum>
          <Datum name="Ingresado" value={yesNo(e.wasHospitalized)}>{fill('wasHospitalized', YES_NO)}</Datum>
          <Datum name="Discapacidad permanente" value={yesNo(e.permanentDisability)}>{fill('permanentDisability', YES_NO)}</Datum>
          <Datum name="Anomalía congénita" value={yesNo(e.anomaly)}>{fill('anomaly', YES_NO)}</Datum>
          <Datum name="Falleció" value={yesNo(e.resultedInDeath)}>{fill('resultedInDeath', YES_NO)}</Datum>
          {(e.resultedInDeath || e.currentStatus === 'Fatal') && <Datum name="Fecha del fallecimiento" value={formatDate(e.deathDate)}>{fill('deathDate', undefined, 'date')}</Datum>}
        </dl>
        <div className="grid gap-x-6 sm:grid-cols-3">
          {text('Laboratorio', 'laboratoryResults', 300)}
          {text('Código MedDRA', 'medDRACode', 200)}
          {text('Clasificación RET', 'retClassification', 200)}
        </div>
      </details>
    </Box>
  );
}
