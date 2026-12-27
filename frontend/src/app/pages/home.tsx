import { Link } from 'react-router-dom';
import { Page, buttonClass } from '../ui/kit';
import { useAuth } from '../context/AuthContext';
import { START } from '../lib/start';

export default function HomePage() {
  const { user } = useAuth();
  return (
    <Page>
      <div className="space-y-6">
        <h1 className="text-3xl font-bold text-[#0A4B8F]">¿Algo no va bien después de una vacuna?</h1>
        <p className="text-xl">Cuéntenoslo. Son unos dos minutos, sin registrarse. Un médico lo va a leer.</p>
        <Link to="/report" className={`${buttonClass()} w-full text-xl`}>Reportar lo que pasó</Link>
        <Link to="/track-report" className={`${buttonClass('plain')} w-full`}>Ver cómo va mi reporte</Link>
        <p className="text-center text-lg"><Link to="/como-se-hace" className="inline-flex min-h-11 items-center text-[#0A4B8F] underline">Ver cómo se hace (medio minuto)</Link></p>
        {user && <Link to={START[user.role]} className={`${buttonClass('plain')} w-full`}>Ir a mi trabajo</Link>}
        <div className="space-y-2 border-t-2 pt-5 text-lg">
          <p><strong>Si es una urgencia</strong>, vaya primero al policlínico o al hospital, o llame al 104.</p>
          <p>Funciona aunque se vaya la conexión: lo que escriba queda guardado y se envía después.</p>
          <p>¿No tiene luz ni teléfono? <Link to="/report/hoja" className="text-[#0A4B8F] underline">Imprima la hoja</Link> y désela a su médico.</p>
        </div>
      </div>
    </Page>
  );
}
