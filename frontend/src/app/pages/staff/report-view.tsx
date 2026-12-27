import type { ReactNode } from 'react';
import { formatDate, formatDateTime } from '../../lib/cuba-time';
import { NOT_REPORTED, age, label, yesNo } from '../../lib/labels';
import type { ReportDetail, ReportVaccination } from '../../services/staff';
import { Notice } from '../../ui/kit';

/** One piece of data. What is missing is said, never hidden, and can be completed in the same place. */
export const Datum = ({ name, value, children }: { name: string; value?: string | null; children?: ReactNode }) => {
  const missing = !value || value === NOT_REPORTED;
  return (
    <div className="py-1">
      <dt className="text-base text-slate-700">{name}</dt>
      <dd className={`text-lg ${missing ? 'italic text-slate-600' : 'font-semibold'}`}>{missing ? (children ?? NOT_REPORTED) : value}</dd>
    </div>
  );
};

export const Box = ({ title, children }: { title: string; children: ReactNode }) => (
  <section className="space-y-3 rounded-lg border-2 border-slate-300 bg-white p-4">
    <h2 className="text-xl font-bold text-[#0A4B8F]">{title}</h2>
    {children}
  </section>
);

export const vaccineWhen = (v: ReportVaccination, reportDate: string) =>
  v.administrationDate ? formatDate(v.administrationDate)
    : v.datePrecision === 'Approximate' ? `Unos días antes del ${formatDate(reportDate)}` : NOT_REPORTED;

/** What the family told, as they wrote it. Nobody can change this part. */
export function FamilyStory({ report }: { report: ReportDetail }) {
  const { reporter, subject } = report;
  return (
    <Box title="Lo que contó la familia">
      {report.prefersCall && <Notice title="Prefiere que le llamen para contarlo." />}
      <ul className="flex flex-wrap gap-2">
        {report.events.filter((e) => e.reportedAs || e.symptomName).map((e) => (
          <li key={e.id} className={`rounded-lg border-2 px-3 py-1 text-lg font-semibold ${e.isWarningSign ? 'border-[#B91C1C] text-[#B91C1C]' : 'border-slate-400'}`}>{e.reportedAs ?? e.symptomName}</li>
        ))}
      </ul>
      {report.narrative && <blockquote className="border-l-4 border-[#0A4B8F] pl-3 text-lg whitespace-pre-wrap">{report.narrative}</blockquote>}
      {report.events.filter((e) => e.description).map((e) => <blockquote key={e.id} className="border-l-4 border-[#0A4B8F] pl-3 text-lg whitespace-pre-wrap">{e.description}</blockquote>)}
      <dl className="grid gap-x-6 sm:grid-cols-2">
        <Datum name="Persona vacunada" value={subject.fullName} />
        <Datum name="Edad y sexo" value={`${age(subject.ageMonths)}, ${label(subject.gender).toLowerCase()}`} />
        {report.vaccinations.map((v) => (
          <Datum key={v.id} name="Vacuna" value={`${v.reportedVaccine ?? v.vaccineName ?? NOT_REPORTED} · ${vaccineWhen(v, report.reportDate)}`} />
        ))}
        <Datum name="Municipio" value={subject.municipalityName && `${subject.municipalityName}, ${subject.provinceName}`} />
        <Datum name="Quién avisa" value={[reporter.fullName, reporter.relationship !== 'NotReported' && label(reporter.relationship), reporter.institution, reporter.professionalLicense].filter(Boolean).join(' · ')} />
        <div className="py-1">
          <dt className="text-base text-slate-700">Contacto</dt>
          <dd className="flex flex-wrap gap-x-4 text-lg font-semibold">
            {reporter.phoneNumber && <a className="min-h-11 text-[#0A4B8F] underline" href={`tel:${reporter.phoneNumber.replace(/[^\d+]/g, '')}`}>Llamar al {reporter.phoneNumber}</a>}
            {reporter.email && <a className="min-h-11 text-[#0A4B8F] underline" href={`mailto:${reporter.email}`}>{reporter.email}</a>}
          </dd>
        </div>
      </dl>
      <p className="text-base text-slate-700">Escrito el {formatDateTime(report.reportDate)}. {label(report.source)}. Recibido el {formatDateTime(report.receivedAt)}.</p>
    </Box>
  );
}

const FIELDS: Record<string, string> = {
  'subject.fullName': 'Nombre', 'subject.identityNumber': 'Carné de identidad', 'subject.ageMonths': 'Edad', 'subject.gender': 'Sexo', 'subject.isPregnant': 'Embarazo',
  'subject.municipalityId': 'Municipio', 'subject.address': 'Dirección', 'subject.phoneNumber': 'Teléfono', 'subject.email': 'Correo',
  'subject.currentMedications': 'Medicinas', 'subject.allergies': 'Alergias', 'subject.medicalHistory': 'Enfermedades',
  'reporter.fullName': 'Nombre de quien avisa', 'reporter.relationship': 'Quién avisa', 'reporter.phoneNumber': 'Teléfono de quien avisa', 'reporter.email': 'Correo de quien avisa',
  'vaccination.vaccineId': 'Vacuna', 'vaccination.lot': 'Lote', 'vaccination.center': 'Centro de vacunación', 'vaccination.administrationDate': 'Fecha de la vacuna', 'vaccination.doseNumber': 'Dosis', 'vaccination.site': 'Lugar del cuerpo',
  'event.symptomId': 'Síntoma del catálogo', 'event.severityLevel': 'Gravedad', 'event.intensity': 'Intensidad', 'event.currentStatus': 'Cómo está', 'event.startDate': 'Empezó', 'event.finishDate': 'Terminó',
  'event.visitedDoctor': 'Lo vio un médico', 'event.wentToEmergencyRoom': 'Fue a urgencias', 'event.wasHospitalized': 'Ingresado', 'event.permanentDisability': 'Discapacidad permanente', 'event.anomaly': 'Anomalía congénita',
  'event.resultedInDeath': 'Falleció', 'event.deathDate': 'Fecha del fallecimiento', 'event.description': 'Descripción',
};

/** Who gave each piece of data that was not in the first report. */
export function History({ report }: { report: ReportDetail }) {
  if (!report.contributions.length) return null;
  const show = (c: ReportDetail['contributions'][number]) =>
    c.field === 'vaccination.vaccineId' ? report.vaccinations.find((v) => v.id === c.itemId)?.vaccineName
      : c.field === 'event.symptomId' ? report.events.find((e) => e.id === c.itemId)?.symptomName
      : c.field === 'subject.municipalityId' ? report.subject.municipalityName
      : c.field === 'subject.ageMonths' ? age(Number(c.value))
      : c.value === 'true' ? 'Sí' : c.value === 'false' ? 'No' : /^\d{4}-\d\d-\d\d$/.test(c.value) ? formatDate(c.value) : label(c.value);
  return (
    <Box title="Datos añadidos después">
      <ul className="space-y-1 text-lg">
        {report.contributions.map((c, n) => (
          <li key={n}><strong>{FIELDS[c.field] ?? c.field}:</strong> {show(c)} <span className="text-base text-slate-700">({c.origin === 'Family' ? 'la familia' : c.by ?? 'un médico'}, {formatDateTime(c.at)})</span></li>
        ))}
      </ul>
    </Box>
  );
}

export { yesNo };
