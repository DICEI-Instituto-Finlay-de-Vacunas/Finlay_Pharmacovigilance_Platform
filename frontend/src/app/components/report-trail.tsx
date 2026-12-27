import { useEffect, useState } from 'react';
import { api } from '@/app/services/api';
import { formatDateTime } from '@/app/lib/cuba-time';

interface TrailItem { at: string; by: string | null; action: string; what: string; fields: string | null }

const WHAT: Record<string, string> = {
  AefiReport: 'el reporte', VaccinatedSubject: 'los datos de la persona', Reporter: 'los datos de quien avisó', Vaccination: 'la vacuna',
  AdverseEvent: 'un síntoma', DataContribution: 'un dato que faltaba', MedicalReviewAssignment: 'la asignación a un médico',
  MedicalReview: 'la evaluación', Alert: 'el aviso al jefe municipal', ReportDuplicate: 'la sospecha de repetido',
};
const DID: Record<string, string> = { Viewed: 'Abrió', Added: 'Añadió', Modified: 'Cambió', Deleted: 'Borró' };

/** Who saw, changed or closed this report, and when. */
export function ReportTrail({ reportId }: { reportId: string }) {
  const [items, setItems] = useState<TrailItem[] | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    api.get<TrailItem[]>(`/Report/${reportId}/trail`).then((r) => setItems(r.data)).catch((e: Error) => setError(e.message));
  }, [reportId]);

  return (
    <details className="mt-6 rounded-lg border-2 border-slate-300 bg-white p-4 text-base">
      <summary className="cursor-pointer text-lg font-semibold text-[#0A4B8F]">Quién vio o cambió este reporte</summary>
      {error && <p role="alert">{error}</p>}
      <ul className="mt-3 divide-y">
        {items?.map((i, n) => (
          <li key={n} className="py-2">
            <span className="text-slate-700">{formatDateTime(i.at)}</span> · <strong>{i.by ?? 'La familia o la plataforma'}</strong>: {DID[i.action] ?? i.action} {WHAT[i.what] ?? i.what}
          </li>
        ))}
      </ul>
    </details>
  );
}
