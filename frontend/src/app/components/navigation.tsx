import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { useAuth, type User } from '@/app/context/AuthContext';
import { flush, pendingOf, useOutbox } from '@/app/offline/outbox';
import { Button, Notice } from '@/app/ui/kit';
import logo from '@/assets/images/logo-small.webp';

const LINKS: Record<User['role'] | 'public', [string, string][]> = {
  public: [['/report', 'Reportar'], ['/track-report', 'Mis reportes'], ['/information', 'Información'], ['/login', 'Entrar']],
  MedicalReviewer: [['/assigned-reports', 'Mis reportes'], ['/staff-report', 'Pasar un reporte'], ['/information', 'Información']],
  SectionResponsible: [['/manage-reports', 'Reportes'], ['/manage-doctors', 'Médicos'], ['/section-manager-dashboard', 'Panel'], ['/information', 'Información']],
  Admin: [
    ['/unassigned-reports', 'Sin asignar'], ['/consultation', 'Reportes'], ['/admin-dashboard', 'Panel'],
    ['/manage-catalog', 'Catálogo'], ['/manage-section-responsible', 'Jefes municipales'], ['/information', 'Información'],
  ],
};

export function Navigation() {
  const { user, isOffline, logout } = useAuth();
  const [open, setOpen] = useState(false);
  const [leaving, setLeaving] = useState(false);
  const navigate = useNavigate();
  useOutbox(); // repaints the counter
  const pending = user ? pendingOf(user.id).length : 0;

  const leave = async () => {
    setLeaving(false);
    await logout();
    navigate('/login');
  };

  return (
    <header className="border-b-2 bg-white print:hidden">
      <div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-4 px-4 py-2">
        <Link to="/" className="mr-auto rounded focus-visible:outline-3 focus-visible:outline-[#F59E0B]">
          <img src={logo} alt="Instituto Finlay de Vacunas. Inicio" width={130} height={38} />
        </Link>
        <button type="button" aria-expanded={open} aria-controls="menu" onClick={() => setOpen(!open)}
          className="min-h-12 rounded-lg border-2 border-[#0A4B8F] px-4 text-lg font-semibold text-[#0A4B8F] lg:hidden">Menú</button>
        <nav id="menu" aria-label="Principal" className={`w-full lg:flex lg:w-auto lg:items-center ${open ? '' : 'hidden'}`}>
          <ul className="lg:flex">
            {LINKS[user?.role ?? 'public'].map(([to, label]) => (
              <li key={to}>
                <NavLink to={to} onClick={() => setOpen(false)}
                  className={({ isActive }) => `flex min-h-12 items-center rounded px-3 text-lg text-[#0A4B8F] hover:bg-[#E8F0F7] ${isActive ? 'font-bold underline underline-offset-8' : ''}`}>{label}</NavLink>
              </li>
            ))}
          </ul>
          {user && (
            <div className="flex items-center gap-3 border-t-2 px-3 py-1 lg:border-t-0">
              <span className="text-base text-slate-700">{user.name}</span>
              <button type="button" className="min-h-12 px-2 text-lg font-semibold text-[#B91C1C] underline" onClick={() => (pending ? setLeaving(true) : void leave())}>Salir</button>
            </div>
          )}
        </nav>
      </div>
      {user && (isOffline || pending > 0) && (
        <div role="status" className="border-t-2 bg-amber-50 px-4 py-2 text-base text-slate-900">
          <div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-4">
            {isOffline && <span>Sin conexión. Puede seguir trabajando: se envía cuando vuelva.</span>}
            {pending > 0 && <span><strong>{pending}</strong> por enviar, guardado en este equipo.</span>}
            {pending > 0 && <button type="button" className="min-h-11 font-semibold text-[#0A4B8F] underline" onClick={() => void flush(true)}>Enviar ahora</button>}
          </div>
        </div>
      )}
      {leaving && (
        <div className="mx-auto max-w-5xl p-4">
          <Notice tone="danger" role="alertdialog" title={`Tiene ${pending} por enviar en este equipo. Si sale ahora, se borra y se pierde.`}>
            <div className="mt-3 flex flex-wrap gap-3">
              <Button onClick={() => setLeaving(false)}>Seguir aquí</Button>
              <Button tone="danger" onClick={() => void leave()}>Salir y borrar</Button>
            </div>
          </Notice>
        </div>
      )}
    </header>
  );
}
