import { useEffect, useState } from 'react';
import { Link, useLocation, useSearchParams } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { useOutbox } from '../../offline/outbox';
import { getMyReports, keepForLater, type Fresh, type Paged, type ReportListItem } from '../../services/staff';
import { formatDate, formatMoment } from '../../lib/cuba-time';
import { Button, Loading, Notice, Page, TextField } from '../../ui/kit';
import { Pager, Summary, Tabs, Tag, Tags } from './shared';

const SIZE = 20;

export default function ReviewerListPage() {
  const { user, isOffline } = useAuth();
  const [params, setParams] = useSearchParams();
  const { key: asked } = useLocation(); // changes with every press, also on the tab that is already open
  const state = params.get('ver') ?? 'pendientes';
  const page = Number(params.get('pagina') ?? 1);
  const search = params.get('buscar') ?? '';
  const urgent = params.get('urgentes') === 'si';
  const [typed, setTyped] = useState(search);
  const [data, setData] = useState<Fresh<Paged<ReportListItem>> | null>(null);
  const [error, setError] = useState('');
  const { items: outbox } = useOutbox();
  const sent = outbox.filter((i) => i.kind === 'review' && i.state === 'sent').length;

  // The address keeps the filters: reloading and going back return to the same place.
  const show = (change: Record<string, string>) =>
    setParams((p) => {
      setData(null); // never old lines under a new page number
      p.delete('pagina');
      Object.entries(change).forEach(([k, v]) => (v ? p.set(k, v) : p.delete(k)));
      return p;
    });

  useEffect(() => {
    let current = true;
    setError('');
    getMyReports(user!.id, { state: { pendientes: 'open', cerrados: 'done' }[state], search, urgent, pageNumber: page, pageSize: SIZE })
      .then((d) => {
        if (!current) return;
        setData(d);
        if (state === 'pendientes' && !d.savedAt) void keepForLater(user!.id, d.value.items);
      })
      .catch((e: Error) => current && setError(e.message));
    return () => { current = false; };
  }, [user, state, search, urgent, page, isOffline, sent, asked]);

  const waiting = (id: string) => outbox.find((i) => i.kind === 'review' && i.subject === id && i.state !== 'sent');

  return (
    <Page wide>
      <div className="space-y-5">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Mis reportes</h1>
        <Tabs value={state} onChange={(ver) => show({ ver })} tabs={[
          { value: 'pendientes', label: 'Por revisar', count: state === 'pendientes' ? data?.value.totalCount : undefined },
          { value: 'cerrados', label: 'Cerrados' }]} />
        <form className="flex flex-wrap items-end gap-3" role="search" onSubmit={(e) => { e.preventDefault(); show({ buscar: typed.trim() }); }}>
          <div className="min-w-56 grow"><TextField label="Buscar" placeholder="Nombre, código o teléfono" type="search" value={typed} onChange={(e) => setTyped(e.target.value)} /></div>
          <Button type="submit" tone="plain">Buscar</Button>
          <label className="flex min-h-12 items-center gap-2 text-lg"><input type="checkbox" className="size-5 accent-[#0A4B8F]" checked={urgent} onChange={(e) => show({ urgentes: e.target.checked ? 'si' : '' })} />Solo con señales de alarma</label>
        </form>

        {data?.savedAt && <Notice tone="warning">Sin conexión. Es lo que había el {formatMoment(data.savedAt)}.</Notice>}
        {error && !data && <Notice tone="danger" role="alert">{error}</Notice>}
        {!data && !error && <Loading />}
        {data && !data.value.items.length && <p className="text-lg">{search || urgent ? 'Ningún reporte coincide.' : state === 'pendientes' ? 'No tiene reportes por revisar.' : 'Todavía no ha cerrado ningún reporte.'}</p>}

        <ul className="space-y-3">
          {data?.value.items.map((r) => {
            const pending = waiting(r.id);
            return (
              <li key={r.id}>
                <Link to={`/assigned-reports/${r.id}`} className={`block space-y-1 rounded-lg border-2 border-l-8 bg-white p-4 hover:bg-[#E8F0F7] focus-visible:outline-3 focus-visible:outline-[#F59E0B] ${r.isUrgent ? 'border-[#B91C1C]' : r.isLate ? 'border-[#B45309]' : 'border-slate-400'}`}>
                  <Tags report={r} />
                  {pending && <Tag tone={pending.state === 'rejected' ? 'danger' : 'warning'}>{pending.state === 'rejected' ? 'Hay que revisarlo otra vez' : 'Evaluado. Pendiente de enviar'}</Tag>}
                  <Summary report={r} />
                  {r.dueAt && <p className="text-base text-slate-700">Para antes del {formatDate(r.dueAt)}</p>}
                </Link>
              </li>
            );
          })}
        </ul>
        {data && <Pager page={page} size={SIZE} total={data.value.totalCount} onChange={(p) => { show({ pagina: String(p) }); window.scrollTo(0, 0); }} />}
      </div>
    </Page>
  );
}
