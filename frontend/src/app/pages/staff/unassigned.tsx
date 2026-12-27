import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getMunicipalityNameById, getProvinceNameById } from '../../data/municipalities';
import { getHeads, getUnassigned, routeReport, type Paged, type ReportListItem } from '../../services/staff';
import { Button, Loading, Notice, Page } from '../../ui/kit';
import { Pager, Summary, Tags } from './shared';

type Head = { id: string; userName: string; provinceId: number; municipalityId: number };

/** Reports of a municipality without a municipal head, or whose municipality is not known. */
export default function UnassignedPage() {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Paged<ReportListItem> | null>(null);
  const [heads, setHeads] = useState<Head[]>([]);
  const [chosen, setChosen] = useState<Record<string, string>>({});
  const [message, setMessage] = useState<{ tone: 'success' | 'danger'; text: string } | null>(null);

  const load = useCallback(() => getUnassigned(page).then(setData).catch((e: Error) => setMessage({ tone: 'danger', text: e.message })), [page]);
  useEffect(() => void load(), [load]);
  useEffect(() => void getHeads().then((h) => setHeads(h.items)).catch(() => {}), []);

  const name = (h: Head) => `${getMunicipalityNameById(h.provinceId, h.municipalityId)}, ${getProvinceNameById(h.provinceId)} (${h.userName})`;

  const send = async (report: ReportListItem) => {
    try {
      await routeReport(report.id, chosen[report.id]);
      setMessage({ tone: 'success', text: `${report.notificationNumber} enviado a ${name(heads.find((h) => h.id === chosen[report.id])!)}.` });
      await load();
    } catch (e) {
      setMessage({ tone: 'danger', text: (e as Error).message });
    }
  };

  return (
    <Page wide>
      <div className="space-y-5">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">Reportes sin jefe municipal{data ? ` (${data.totalCount})` : ''}</h1>
        <p className="text-lg">Su municipio no tiene jefe o no lo dijeron. Envíelos a quien deba atenderlos, o <Link className="text-[#0A4B8F] underline" to="/manage-section-responsible">añada un jefe municipal</Link>: recibirá los de su municipio sin hacer nada más.</p>
        <div aria-live="polite">{message && <Notice tone={message.tone}>{message.text}</Notice>}</div>
        {!data && !message && <Loading />}
        {data && !data.items.length && <p className="text-lg">No hay ninguno pendiente.</p>}
        <ul className="space-y-3">
          {data?.items.map((r) => (
            <li key={r.id} className={`space-y-3 rounded-lg border-2 border-l-8 bg-white p-4 ${r.isUrgent ? 'border-[#B91C1C]' : 'border-slate-400'}`}>
              <div className="space-y-1">
                <Tags report={r} />
                <Summary report={r} />
                <p className="text-lg">Municipio: <strong>{r.municipalityName ? `${r.municipalityName}, ${r.provinceName}` : 'no informado'}</strong></p>
              </div>
              <div className="flex flex-wrap gap-3">
                <select aria-label={`Jefe municipal para ${r.notificationNumber}`} className="min-h-12 min-w-48 grow rounded-lg border-2 border-slate-500 bg-white px-3 text-lg" value={chosen[r.id] ?? ''} onChange={(e) => setChosen({ ...chosen, [r.id]: e.target.value })}>
                  <option value="">Elija un jefe municipal…</option>
                  {[...heads].sort((a, b) => name(a).localeCompare(name(b), 'es')).map((h) => <option key={h.id} value={h.id}>{name(h)}</option>)}
                </select>
                <Button disabled={!chosen[r.id]} onClick={() => void send(r)}>Enviar</Button>
              </div>
            </li>
          ))}
        </ul>
        {data && <Pager page={page} size={20} total={data.totalCount} onChange={(p) => { setData(null); setPage(p); window.scrollTo(0, 0); }} />}
      </div>
    </Page>
  );
}
