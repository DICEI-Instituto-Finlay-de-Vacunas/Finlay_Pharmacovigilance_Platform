export function Footer() {
  return (
    <footer className="border-t-2 bg-slate-100 px-4 py-6 text-base text-slate-800 print:hidden">
      <div className="mx-auto max-w-5xl space-y-1">
        <p className="font-semibold">Farmacovigilancia · Instituto Finlay de Vacunas</p>
        <p>Ave. 21 No. 19810 e/ 198 y 200, Atabey, Playa, La Habana</p>
        <p>
          <a className="underline" href="tel:+5372086086">+53 7208 6086</a> · <a className="underline" href="tel:+5372080976">+53 7208 0976</a> ·{' '}
          <a className="underline" href="mailto:farmacovigilancia@finlay.edu.cu">farmacovigilancia@finlay.edu.cu</a>
        </p>
      </div>
    </footer>
  );
}
