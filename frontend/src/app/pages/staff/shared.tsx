import type { ReactNode } from 'react';
import { Button } from '../../ui/kit';
import { formatDate } from '../../lib/cuba-time';
import { age, label } from '../../lib/labels';
import type { ReportListItem } from '../../services/staff';

export const Tag = ({ tone, children }: { tone: 'danger' | 'warning' | 'info' | 'success'; children: ReactNode }) => (
  <span className={`inline-block rounded px-2 py-0.5 text-base font-semibold ${{ danger: 'bg-[#B91C1C] text-white', warning: 'bg-amber-200 text-amber-950', info: 'bg-[#E8F0F7] text-[#062D54]', success: 'bg-[#E8F5EB] text-[#1F5329]' }[tone]}`}>{children}</span>
);

export const Tags = ({ report }: { report: ReportListItem }) => (
  <span className="flex flex-wrap gap-2">
    {report.isUrgent && <Tag tone="danger">Señales de alarma</Tag>}
    {report.isLate && <Tag tone="warning">Atrasado</Tag>}
    {report.prefersCall && <Tag tone="info">Pide que le llamen</Tag>}
    {report.source !== 'Web' && <Tag tone="info">{label(report.source)}</Tag>}
    {/* Without a captcha service nobody is verified, so saying it would mean nothing. */}
    {!!import.meta.env.VITE_FRIENDLYCAPTCHA_SITE_KEY && !report.senderVerified && <Tag tone="info">Remitente sin comprobar</Tag>}
  </span>
);

export const Summary = ({ report }: { report: ReportListItem }) => (
  <>
    <p className="text-xl font-bold">{report.patientName || 'Sin nombre'}, {age(report.ageMonths)}</p>
    <p className="text-lg">{report.events.filter(Boolean).join(', ') || 'Síntomas no informados'}</p>
    <p className="text-base text-slate-700">
      {report.notificationNumber} · {report.vaccines.filter(Boolean).join(', ') || 'Vacuna no informada'} · Llegó el {formatDate(report.receivedAt)}
    </p>
  </>
);

export function Tabs({ tabs, value, onChange }: { tabs: { value: string; label: string; count?: number }[]; value: string; onChange: (v: string) => void }) {
  return (
    <div className="flex flex-wrap gap-2" role="group" aria-label="Qué ver">
      {tabs.map((t) => (
        <button key={t.value} type="button" aria-pressed={value === t.value} onClick={() => onChange(t.value)}
          className={`min-h-12 cursor-pointer rounded-lg border-2 border-[#0A4B8F] px-4 text-lg font-semibold ${value === t.value ? 'bg-[#0A4B8F] text-white' : 'bg-white text-[#0A4B8F]'}`}>
          {t.label}{t.count !== undefined && ` (${t.count})`}
        </button>
      ))}
    </div>
  );
}

export function Pager({ page, size, total, onChange }: { page: number; size: number; total: number; onChange: (page: number) => void }) {
  const pages = Math.max(1, Math.ceil(total / size));
  if (pages === 1) return null;
  return (
    <nav aria-label="Páginas" className="flex items-center justify-between gap-3">
      <Button tone="plain" disabled={page <= 1} onClick={() => onChange(page - 1)}>Anterior</Button>
      <span className="text-lg">Página {page} de {pages}</span>
      <Button tone="plain" disabled={page >= pages} onClick={() => onChange(page + 1)}>Siguiente</Button>
    </nav>
  );
}
