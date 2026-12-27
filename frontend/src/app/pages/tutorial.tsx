import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Button, Page, buttonClass } from '../ui/kit';

const Mark = ({ children, round }: { children: ReactNode; round?: boolean }) => (
  <p className="flex min-h-12 items-center gap-3 rounded-lg border-2 border-[#0A4B8F] bg-[#E8F0F7] px-3 text-lg font-semibold">
    <span className={`grid size-5 shrink-0 place-items-center bg-[#0A4B8F] text-sm leading-none text-white ${round ? 'rounded-full' : 'rounded'}`}>{round ? '●' : '✓'}</span>{children}
  </p>
);

/** Few words on purpose: it has to be read in much less than a minute (there is a test for it). */
const STEPS: { title: string; text: string; drawing: ReactNode }[] = [
  { title: 'Marque lo que pasa', text: 'Si no está en la lista, cuéntelo con sus palabras.', drawing: <Mark>Fiebre</Mark> },
  { title: '¿No lo sabe? También vale', text: 'No hace falta la tarjeta de vacunación.', drawing: <><Mark round>No sé cuál</Mark><Mark round>No me acuerdo</Mark></> },
  {
    title: 'Envíe, haya o no conexión', text: 'Sin conexión queda guardado en el teléfono. Abra la página cuando la tenga y se envía.',
    drawing: <p className="flex items-center justify-between gap-2 text-xl font-bold"><span className="rounded-lg border-2 border-[#B45309] bg-amber-50 px-3 py-2">Guardado</span><span>→</span><span className="rounded-lg border-2 border-[#1F5329] bg-[#E8F5EB] px-3 py-2">Enviado</span></p>,
  },
  {
    title: 'Anote el código', text: 'Con él ve cómo va. Un médico lo lee y, si hace falta, le llama.',
    drawing: <p className="rounded-lg border-2 border-[#1F5329] bg-[#E8F5EB] p-3 text-center font-mono text-3xl font-bold tracking-widest">K7M-4PQ</p>,
  },
];

/** How to report, for whoever wants to see it before. Nobody is brought here: the report is always one tap away. */
export default function TutorialPage() {
  const [step, setStep] = useState(0);
  const heading = useRef<HTMLHeadingElement>(null);
  const moved = useRef(false);
  useEffect(() => { if (moved.current) heading.current?.focus(); }, [step]);
  const go = (to: number) => { moved.current = true; setStep(to); };
  const { title, text, drawing } = STEPS[step];

  return (
    <Page>
      <div className="space-y-5">
        <Link to="/report" className={`${buttonClass()} w-full text-xl`}>Reportar ya</Link>
        <section aria-label="Cómo se hace" className="space-y-4 rounded-lg border-2 border-slate-300 bg-white p-4">
          <p className="text-base text-slate-700">{step + 1} de {STEPS.length}</p>
          <h1 ref={heading} tabIndex={-1} className="text-2xl font-bold text-[#0A4B8F] outline-none">{title}</h1>
          <div aria-hidden="true" className="space-y-2">{drawing}</div>
          <p className="text-lg">{text}</p>
          <div className="flex flex-wrap gap-3">
            {step < STEPS.length - 1 && <Button tone="plain" className="grow" onClick={() => go(step + 1)}>Siguiente</Button>}
            {step > 0 && <Button tone="quiet" onClick={() => go(step - 1)}>Atrás</Button>}
          </div>
        </section>
      </div>
    </Page>
  );
}
